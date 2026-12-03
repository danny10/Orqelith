using OrqelithCommon.Helpers;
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
using OrqelithCommon.Dto;
using OrqelithCommon.Contracts;
using OrqelithCommon.Security;

namespace OrqelithClientes.Modules.Personas.Services;

public sealed class PersonaService : IPersonaService
{
    private readonly IPersonaRepository _repository;
    private readonly IModuleAdmission _admission;
    private readonly TimeProvider _clock;
    public PersonaService(IPersonaRepository repository, IModuleAdmission admission, TimeProvider? clock = null)
    {
        _repository = repository;
        _admission = admission;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<PersonaResponseDto> CreateAsync(CreatePersonaDto dto, Guid propietarioUsuarioId)
    {
        ValidateName(dto.TipoPersona, dto.Nombres, dto.Apellidos, dto.RazonSocial);
        if (propietarioUsuarioId == Guid.Empty)
            throw new UnauthorizedAppException("Usuario inválido.");
        await _admission.RequireNewOperationAsync(BusinessModules.Clientes);
        var entity = PersonaMapper.ToEntity(dto);
        entity.FechaCreacionUtc = _clock.GetUtcNow();
        _ = DocumentIdentity.ComparisonKey(entity.TipoDocumento, entity.NumeroDocumento);
        entity.PropietarioUsuarioId = propietarioUsuarioId;
        if (await _repository.ExistsDocumentoAsync(entity.TipoDocumento, entity.NumeroDocumento, propietarioUsuarioId))
            throw new ConflictException("Ya existe una persona con este tipo y número de documento.");
        await _repository.AddAsync(entity);
        try
        {
            if (await _repository.SaveChangesAsync() == 0)
                throw new InvalidOperationException("No se confirmaron cambios en la persistencia.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            throw new ConflictException("No fue posible guardar la persona. Verifique si el documento ya existe.");
        }
        return PersonaMapper.ToResponse(entity);
    }

    public async Task<IReadOnlyList<PersonaResponseDto>> GetAsync(PersonasListRequestDto request,
        Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var items = await _repository.GetAsync(request, propietarioUsuarioId, esAdministrador,
            cancellationToken: cancellationToken);
        if (request.Id.HasValue && items.Count == 0)
            throw new NotFoundException("Persona no encontrada.");
        return items.Select(PersonaMapper.ToResponse).ToList();
    }

    public async Task<PagedResponseDto<PersonaResponseDto>> PageAsync(PersonasListRequestDto request,
        Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var (total, items) = await _repository.PageAsync(request, propietarioUsuarioId, esAdministrador, cancellationToken);
        return PagedResponseDto<PersonaResponseDto>.Create(request.Pagina, request.TamanoPagina,
            total, items.Select(PersonaMapper.ToResponse).ToList());
    }

    // Scoped operational reference for creating a charge; never an unrestricted client search.
    // The controller authorizes CobrosCreate, and the existing DbContext filter enforces the tenant.
    public async Task<PersonaSummaryDto> GetChargeReferenceAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default)
    {
        if (id == Guid.Empty || actorId == Guid.Empty)
            throw new BusinessException("Identificador de cliente inválido.");
        var items = await _repository.GetAsync(new PersonasListRequestDto { Id = id }, actorId,
            esAdministrador: true, cancellationToken: cancellationToken);
        var person = items.SingleOrDefault() ?? throw new NotFoundException("Persona no encontrada.");
        return PersonaMapper.ToSummary(person);
    }

    public async Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto,
        Guid propietarioUsuarioId, bool esAdministrador)
    {
        var items = await _repository.GetAsync(new PersonasListRequestDto { Id = id },
            propietarioUsuarioId, esAdministrador, tracked: true);
        var persona = items.SingleOrDefault() ?? throw new NotFoundException("Persona no encontrada.");
        ConcurrencyVersion.RequireMatch(dto.RowVersion, persona.RowVersion);
        ValidateName(persona.TipoPersona,
            dto.Has(nameof(dto.Nombres)) ? dto.Nombres : persona.Nombres,
            dto.Has(nameof(dto.Apellidos)) ? dto.Apellidos : persona.Apellidos,
            dto.Has(nameof(dto.RazonSocial)) ? dto.RazonSocial : persona.RazonSocial);
        PersonaMapper.ApplyPatch(persona, dto);
        persona.FechaActualizacionUtc = _clock.GetUtcNow();
        try
        {
            if (await _repository.SaveChangesAsync() == 0)
                throw new InvalidOperationException("No se confirmaron cambios en la persistencia.");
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
