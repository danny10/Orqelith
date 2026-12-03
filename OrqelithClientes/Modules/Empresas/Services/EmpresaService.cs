using OrqelithCommon.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Entities;
using OrqelithClientes.Modules.Empresas.Mapper;
using OrqelithClientes.Modules.Empresas.Repository;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Mapper;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Dto;
using OrqelithCommon.Contracts;
using OrqelithCommon.Security;

namespace OrqelithClientes.Modules.Empresas.Services;

public sealed class EmpresaService : IEmpresaService
{
    private readonly IEmpresaRepository _repository;

    private readonly IModuleAdmission _admission;
    private readonly TimeProvider _clock;
    public EmpresaService(IEmpresaRepository repository, IModuleAdmission admission, TimeProvider? clock = null)
    {
        _repository = repository;
        _admission = admission;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<EmpresaResponseDto> CreateAsync(CrearEmpresaDto dto, Guid propietarioUsuarioId)
    {
        ValidarRequeridos(dto.TipoDocumento, dto.NumeroDocumento, dto.RazonSocial, dto.Email, dto.Pais);
        if (propietarioUsuarioId == Guid.Empty)
            throw new UnauthorizedAppException("Usuario inválido.");
        await _admission.RequireNewOperationAsync(BusinessModules.Clientes);
        var (persona, empresa) = EmpresaMapper.ToEntities(dto);
        persona.FechaCreacionUtc = empresa.FechaCreacionUtc = _clock.GetUtcNow();
        _ = DocumentIdentity.ComparisonKey(persona.TipoDocumento, persona.NumeroDocumento);
        persona.PropietarioUsuarioId = propietarioUsuarioId;
        if (await _repository.ExistsDocumentoAsync(persona.TipoDocumento, persona.NumeroDocumento, propietarioUsuarioId))
            throw new ConflictException("Ya existe una persona con este tipo y número de documento.");

        _repository.AddEmpresaNueva(persona, empresa);
        try
        {
            // Dos entidades, un mismo DbContext y un solo SaveChanges: transacción de EF Core.
            if (await _repository.SaveChangesAsync() == 0)
                throw new InvalidOperationException("No se confirmaron cambios en la persistencia.");
        }
        catch (DbUpdateException ex) when (EsDuplicado(ex))
        {
            throw new ConflictException("Ya existe una persona con este tipo y número de documento.");
        }
        return EmpresaMapper.ToResponse(persona, empresa);
    }

    public async Task<IReadOnlyList<EmpresaResponseDto>> GetAsync(EmpresasListRequestDto request,
        Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var persons = await _repository.GetAsync(request, propietarioUsuarioId, esAdministrador,
            cancellationToken: cancellationToken);
        if (request.Id.HasValue && persons.Count == 0)
            throw new NotFoundException("Empresa no encontrada.");
        return await MapCompaniesAsync(persons, propietarioUsuarioId, esAdministrador, cancellationToken);
    }

    public async Task<PagedResponseDto<EmpresaResponseDto>> PageAsync(EmpresasListRequestDto request,
        Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var (total, persons) = await _repository.PageAsync(request, propietarioUsuarioId, esAdministrador, cancellationToken);
        var responses = await MapCompaniesAsync(persons, propietarioUsuarioId, esAdministrador, cancellationToken);
        return PagedResponseDto<EmpresaResponseDto>.Create(request.Pagina, request.TamanoPagina, total, responses);
    }

    public async Task<EmpresaResponseDto> UpdateAsync(Guid id, ActualizarEmpresaDto dto,
        Guid propietarioUsuarioId, bool esAdministrador)
    {
        var persons = await _repository.GetAsync(new EmpresasListRequestDto { Id = id },
            propietarioUsuarioId, esAdministrador, tracked: true);
        var persona = persons.SingleOrDefault() ?? throw new NotFoundException("Empresa no encontrada.");
        var details = await _repository.GetDetailsAsync(new[] { persona.Id }, propietarioUsuarioId,
            esAdministrador, tracked: true);
        var detalle = details.SingleOrDefault();
        ConcurrencyVersion.RequireMatch(dto.RowVersion, persona.RowVersion);
        ConcurrencyVersion.RequireOptionalMatch(dto.EmpresaRowVersion, detalle?.RowVersion);
        var crearDetalle = detalle is null;
        detalle ??= new Empresa { PersonaId = persona.Id };
        EmpresaMapper.ApplyPatch(persona, detalle, dto);
        if (crearDetalle)
            _repository.AddDetalle(detalle);
        // Touch both rows so that the database checks both original row versions even when
        // a partial update changes only one side of the company aggregate.
        var now = _clock.GetUtcNow();
        persona.FechaActualizacionUtc = now;
        detalle.FechaActualizacionUtc = now;
        if (crearDetalle)
            detalle.FechaCreacionUtc = now;
        try
        {
            if (await _repository.SaveChangesAsync() == 0)
                throw new InvalidOperationException("No se confirmaron cambios en la persistencia.");
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(ConcurrencyVersion.ConflictMessage);
        }
        catch (DbUpdateException ex) when (crearDetalle && EsDuplicado(ex))
        {
            throw new ConflictException(ConcurrencyVersion.ConflictMessage);
        }
        return EmpresaMapper.ToResponse(persona, detalle);
    }

    private async Task<IReadOnlyList<EmpresaResponseDto>> MapCompaniesAsync(IReadOnlyList<Persona> persons,
        Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken)
    {
        if (persons.Count == 0)
            return Array.Empty<EmpresaResponseDto>();
        var details = await _repository.GetDetailsAsync(persons.Select(p => p.Id).ToArray(),
            propietarioUsuarioId, esAdministrador, cancellationToken: cancellationToken);
        var byPerson = details.ToDictionary(e => e.PersonaId);
        return persons.Select(p => EmpresaMapper.ToResponse(p,
            byPerson.TryGetValue(p.Id, out var detail) ? detail : null)).ToList();
    }

    private static void ValidarRequeridos(params string?[] valores)
    {
        if (valores.Any(string.IsNullOrWhiteSpace))
            throw new BusinessException("Documento, razón social, correo y país son obligatorios.");
    }

    private static bool EsDuplicado(DbUpdateException error) =>
        error.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number);
}
