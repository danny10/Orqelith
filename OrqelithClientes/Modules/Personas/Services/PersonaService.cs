using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Mapper;
using OrqelithClientes.Modules.Personas.Repository;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Contracts;
using OrqelithCommon.Security;

namespace OrqelithClientes.Modules.Personas.Services;

public sealed class PersonaService : IPersonaService
{
    private readonly IPersonaRepository _repository;
    private readonly IModuleAdmission _admission;
    public PersonaService(IPersonaRepository repository, IModuleAdmission admission)
    {
        _repository = repository;
        _admission = admission;
    }

    public async Task<PersonaResponseDto> CreateAsync(CreatePersonaDto dto, Guid propietarioUsuarioId)
    {
        ValidateName(dto.TipoPersona, dto.Nombres, dto.Apellidos, dto.RazonSocial);
        if (propietarioUsuarioId == Guid.Empty)
            throw new UnauthorizedAppException("Usuario inválido.");
        await _admission.RequireNewOperationAsync(BusinessModules.Clientes);
        var entity = PersonaMapper.ToEntity(dto);
        entity.PropietarioUsuarioId = propietarioUsuarioId;
        if (await _repository.GetByDocumentoAsync(entity.TipoDocumento, entity.NumeroDocumento, propietarioUsuarioId) is not null)
            throw new ConflictException("Ya existe una persona con este tipo y número de documento.");
        await _repository.AddAsync(entity);
        try
        {
            await _repository.SaveChangesAsync();
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
        {
            throw new ConflictException("No fue posible guardar la persona. Verifique si el documento ya existe.");
        }
        return PersonaMapper.ToResponse(entity);
    }

    public Task<PersonaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, propietarioUsuarioId, false, cancellationToken);

    public async Task<PersonaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        PersonaMapper.ToResponse((esAdministrador
            ? await _repository.GetByIdAsync(id, propietarioUsuarioId, true, cancellationToken)
            : await _repository.GetByIdAsync(id, propietarioUsuarioId, cancellationToken))
            ?? throw new NotFoundException("Persona no encontrada."));

    public Task<IReadOnlyList<PersonaResponseDto>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        ListAsync(tipo, propietarioUsuarioId, false, cancellationToken);

    public async Task<IReadOnlyList<PersonaResponseDto>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        (esAdministrador
            ? await _repository.ListAsync(tipo, propietarioUsuarioId, true, cancellationToken)
            : await _repository.ListAsync(tipo, propietarioUsuarioId, cancellationToken))
        .Select(PersonaMapper.ToResponse).ToList();

    public async Task<OrqelithCommon.Dto.PagedResponseDto<PersonaResponseDto>> PageAsync(
        PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        OrqelithCommon.Dto.PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var (total, items) = await _repository.PageAsync(request, propietarioUsuarioId, esAdministrador, cancellationToken);
        return OrqelithCommon.Dto.PagedResponseDto<PersonaResponseDto>.Create(request.Pagina, request.TamanoPagina,
            total, items.Select(PersonaMapper.ToResponse).ToList());
    }

    public Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto, Guid propietarioUsuarioId) =>
        UpdateAsync(id, dto, propietarioUsuarioId, false);

    public async Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto, Guid propietarioUsuarioId, bool esAdministrador)
    {
        Persona persona = (esAdministrador
            ? await _repository.GetByIdAsync(id, propietarioUsuarioId, true)
            : await _repository.GetByIdAsync(id, propietarioUsuarioId))
            ?? throw new NotFoundException("Persona no encontrada.");
        ConcurrencyVersion.RequireMatch(dto.RowVersion, persona.RowVersion);
        ValidateName(persona.TipoPersona, dto.Nombres, dto.Apellidos, dto.RazonSocial);
        persona.Nombres = dto.Nombres?.Trim();
        persona.Apellidos = dto.Apellidos?.Trim();
        persona.RazonSocial = dto.RazonSocial?.Trim();
        persona.Email = dto.Email.Trim();
        persona.Telefono = dto.Telefono?.Trim();
        persona.Direccion = dto.Direccion?.Trim();
        persona.Ciudad = dto.Ciudad?.Trim();
        persona.Departamento = dto.Departamento?.Trim();
        persona.Pais = dto.Pais.Trim();
        persona.Activo = dto.Activo;
        persona.FechaActualizacionUtc = DateTimeOffset.UtcNow;
        try
        {
            await _repository.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(ConcurrencyVersion.ConflictMessage);
        }
        return PersonaMapper.ToResponse(persona);
    }

    private static void ValidateName(TipoPersona tipo, string? nombres, string? apellidos, string? razonSocial)
    {
        if (tipo == TipoPersona.Natural)
        {
            if (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(apellidos))
                throw new BusinessException("La persona natural necesita nombres y apellidos.");
        }
        else if (tipo == TipoPersona.Juridica)
        {
            if (string.IsNullOrWhiteSpace(razonSocial))
                throw new BusinessException("La persona jurídica necesita razón social.");
        }
        else
            throw new BusinessException("Tipo de persona inválido.");
    }
}
