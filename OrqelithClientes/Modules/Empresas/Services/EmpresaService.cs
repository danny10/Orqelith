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
using OrqelithCommon.Exceptions;
using OrqelithCommon.Contracts;
using OrqelithCommon.Security;

namespace OrqelithClientes.Modules.Empresas.Services;

public sealed class EmpresaService : IEmpresaService
{
    private readonly IEmpresaRepository _repository;

    private readonly IModuleAdmission _admission;
    public EmpresaService(IEmpresaRepository repository, IModuleAdmission admission)
    {
        _repository = repository;
        _admission = admission;
    }

    public async Task<EmpresaResponseDto> CreateAsync(CrearEmpresaDto dto, Guid propietarioUsuarioId)
    {
        ValidarRequeridos(dto.TipoDocumento, dto.NumeroDocumento, dto.RazonSocial, dto.Email, dto.Pais);
        if (propietarioUsuarioId == Guid.Empty)
            throw new UnauthorizedAppException("Usuario inválido.");
        await _admission.RequireNewOperationAsync(BusinessModules.Clientes);
        var (persona, empresa) = EmpresaMapper.ToEntities(dto);
        persona.PropietarioUsuarioId = propietarioUsuarioId;
        if (await _repository.ExistsDocumentoAsync(persona.TipoDocumento, persona.NumeroDocumento, propietarioUsuarioId))
            throw new ConflictException("Ya existe una persona con este tipo y número de documento.");

        _repository.AddEmpresaNueva(persona, empresa);
        try
        {
            // Dos entidades, un mismo DbContext y un solo SaveChanges: transacción de EF Core.
            await _repository.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (EsDuplicado(ex))
        {
            throw new ConflictException("Ya existe una persona con este tipo y número de documento.");
        }
        return EmpresaMapper.ToResponse(persona, empresa);
    }

    public Task<EmpresaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, propietarioUsuarioId, false, cancellationToken);

    public async Task<EmpresaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var persona = (esAdministrador
            ? await _repository.GetPersonaJuridicaAsync(id, propietarioUsuarioId, true, cancellationToken)
            : await _repository.GetPersonaJuridicaAsync(id, propietarioUsuarioId, cancellationToken))
            ?? throw new NotFoundException("Empresa no encontrada.");
        var detalle = esAdministrador
            ? await _repository.GetDetalleAsync(id, propietarioUsuarioId, true, cancellationToken)
            : await _repository.GetDetalleAsync(id, propietarioUsuarioId, cancellationToken);
        return EmpresaMapper.ToResponse(persona, detalle);
    }

    public Task<IReadOnlyList<EmpresaResponseDto>> ListAsync(Guid propietarioUsuarioId, CancellationToken cancellationToken = default) =>
        ListAsync(propietarioUsuarioId, false, cancellationToken);

    public async Task<IReadOnlyList<EmpresaResponseDto>> ListAsync(Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        // Incluye personas jurídicas previas aunque no tengan aún fila en Empresa.
        var personas = esAdministrador
            ? await _repository.ListPersonasJuridicasAsync(propietarioUsuarioId, true, cancellationToken)
            : await _repository.ListPersonasJuridicasAsync(propietarioUsuarioId, cancellationToken);
        if (personas.Count == 0)
            return Array.Empty<EmpresaResponseDto>();
        var ids = personas.Select(p => p.Id).ToArray();
        var detalles = (esAdministrador
            ? await _repository.ListDetallesAsync(ids, propietarioUsuarioId, true, cancellationToken)
            : await _repository.ListDetallesAsync(ids, propietarioUsuarioId, cancellationToken)).ToDictionary(e => e.PersonaId);
        return personas.Select(p => EmpresaMapper.ToResponse(
            p, detalles.TryGetValue(p.Id, out var d) ? d : null)).ToList();
    }

    public async Task<OrqelithCommon.Dto.PagedResponseDto<EmpresaResponseDto>> PageAsync(
        EmpresasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        OrqelithCommon.Dto.PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var (total, personas) = await _repository.PagePersonasJuridicasAsync(
            request, propietarioUsuarioId, esAdministrador, cancellationToken);
        if (personas.Count == 0)
            return OrqelithCommon.Dto.PagedResponseDto<EmpresaResponseDto>.Create(request.Pagina, request.TamanoPagina,
                total, Array.Empty<EmpresaResponseDto>());
        var ids = personas.Select(p => p.Id).ToArray();
        var details = (await _repository.ListDetallesAsync(ids, propietarioUsuarioId, esAdministrador, cancellationToken))
            .ToDictionary(e => e.PersonaId);
        return OrqelithCommon.Dto.PagedResponseDto<EmpresaResponseDto>.Create(request.Pagina, request.TamanoPagina,
            total, personas.Select(p => EmpresaMapper.ToResponse(p,
                details.TryGetValue(p.Id, out var detail) ? detail : null)).ToList());
    }

    public Task<EmpresaResponseDto> UpdateAsync(Guid id, ActualizarEmpresaDto dto, Guid propietarioUsuarioId) =>
        UpdateAsync(id, dto, propietarioUsuarioId, false);

    public async Task<EmpresaResponseDto> UpdateAsync(Guid id, ActualizarEmpresaDto dto, Guid propietarioUsuarioId, bool esAdministrador)
    {
        if (string.IsNullOrWhiteSpace(dto.RazonSocial) || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Pais))
            throw new BusinessException("Razón social, email y país son obligatorios.");

        var persona = (esAdministrador
            ? await _repository.GetPersonaJuridicaAsync(id, propietarioUsuarioId, true)
            : await _repository.GetPersonaJuridicaAsync(id, propietarioUsuarioId))
            ?? throw new NotFoundException("Empresa no encontrada.");
        var detalle = esAdministrador
            ? await _repository.GetDetalleAsync(id, propietarioUsuarioId, true)
            : await _repository.GetDetalleAsync(id, propietarioUsuarioId);
        ConcurrencyVersion.RequireMatch(dto.RowVersion, persona.RowVersion);
        ConcurrencyVersion.RequireOptionalMatch(dto.EmpresaRowVersion, detalle?.RowVersion);
        var crearDetalle = detalle is null;
        if (detalle is null)
        {
            // Compatibilidad con registros jurídicos que existían antes de agregar la tabla Empresa.
            detalle = new Empresa { PersonaId = persona.Id };
            _repository.AddDetalle(detalle);
        }

        persona.RazonSocial = dto.RazonSocial.Trim();
        persona.Email = dto.Email.Trim();
        persona.Telefono = dto.Telefono?.Trim();
        persona.Direccion = dto.Direccion?.Trim();
        persona.Ciudad = dto.Ciudad?.Trim();
        persona.Departamento = dto.Departamento?.Trim();
        persona.Pais = dto.Pais.Trim();
        persona.Activo = dto.Activo;
        persona.FechaActualizacionUtc = DateTimeOffset.UtcNow;

        detalle.NombreComercial = dto.NombreComercial?.Trim();
        detalle.RepresentanteLegal = dto.RepresentanteLegal?.Trim();
        detalle.ActividadEconomicaCiiu = dto.ActividadEconomicaCiiu?.Trim();
        detalle.MatriculaMercantil = dto.MatriculaMercantil?.Trim();
        detalle.DigitoVerificacion = dto.DigitoVerificacion?.Trim();
        detalle.FechaActualizacionUtc = DateTimeOffset.UtcNow;
        try
        {
            await _repository.SaveChangesAsync();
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

    private static void ValidarRequeridos(params string?[] valores)
    {
        if (valores.Any(string.IsNullOrWhiteSpace))
            throw new BusinessException("Documento, razón social, correo y país son obligatorios.");
    }

    private static bool EsDuplicado(DbUpdateException error) =>
        error.InnerException is SqlException sql && (sql.Number is 2601 or 2627);
}
