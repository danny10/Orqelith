using OrqelithCobros.Core;
using OrqelithCommon.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Integrations;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Mapper;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Contracts;
using OrqelithCommon.Security;
using OrqelithCommon.Dto;

namespace OrqelithCobros.Modules.Cobros.Services;

public sealed class CobroService : ICobroService
{
    private readonly ICobroRepository _cobros;
    private readonly IIdempotencyRepository _idempotency;
    private readonly IClientesApiClient _clientes;
    private readonly IModuleAdmission _admission;
    private readonly TimeProvider _clock;
    public CobroService(ICobroRepository cobros, IIdempotencyRepository idempotency, IClientesApiClient clientes, IModuleAdmission admission, TimeProvider? clock = null)
    {
        _cobros = cobros;
        _idempotency = idempotency;
        _clientes = clientes;
        _admission = admission;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<CobroResponseDto> CreateAsync(CreateCobroDto dto, Guid usuarioId, string idempotencyKey)
    {
        idempotencyKey = IdempotencyKey.Normalize(idempotencyKey);
        if (dto.PersonaId == Guid.Empty || dto.FechaVencimiento == default ||
            !FinancialAmounts.IsValid(dto.ValorTotal))
            throw new BusinessException("Verifique el cliente, el vencimiento y el valor (máximo dos decimales).");
        if (string.IsNullOrWhiteSpace(dto.Descripcion) || !string.Equals(dto.Moneda, Cobro.DefaultCurrency, StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("La descripción es obligatoria y la moneda admitida en esta fase es COP.");
        if (dto.TipoCobro is not (TipoCobro.Individual or TipoCobro.Empresarial))
            throw new BusinessException("Tipo de cobro inválido.");
        // Canonical amount for new records; historical hashes remain valid for equivalent requests.
        var hash = CobroRequestHash.Compute(dto);
        var existing = await _idempotency.GetAsync(usuarioId, idempotencyKey);
        if (existing is not null)
        {
            if (!CobroRequestHash.Matches(dto, hash, existing.RequestHash))
                throw new ConflictException("La clave de idempotencia ya se utilizó con otro contenido.");
            return CobroMapper.ToResponse(existing.Cobro);
        }
        // Replay of a committed operation is allowed even when new admissions are paused.
        await _admission.RequireNewOperationAsync(BusinessModules.Cobros);
        var persona = await _clientes.GetPersonaAsync(dto.PersonaId);
        if (!persona.Activo)
            throw new BusinessException("El cliente está inactivo.");
        var requiredType = persona.TipoPersona == TipoPersona.Juridica ? TipoCobro.Empresarial : TipoCobro.Individual;
        if (dto.TipoCobro != requiredType)
            throw new BusinessException("El tipo de cobro no coincide con el tipo de cliente.");
        var cobro = CobroMapper.ToEntity(dto, persona, usuarioId);
        cobro.FechaCreacionUtc = _clock.GetUtcNow();
        await _cobros.AddAsync(cobro);
        await _idempotency.AddAsync(new IdempotencyRecord
        {
            UsuarioId = usuarioId,
            FechaCreacionUtc = cobro.FechaCreacionUtc,
            Clave = idempotencyKey,
            RequestHash = hash,
            CobroId = cobro.Id,
            Cobro = cobro
        });
        try
        {
            if (await _cobros.SaveChangesAsync() == 0)
                throw new InvalidOperationException("No se confirmaron cambios en la persistencia.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number))
        {
            var winner = await _idempotency.GetAsync(usuarioId, idempotencyKey);
            if (winner is not null && CobroRequestHash.Matches(dto, hash, winner.RequestHash))
                return CobroMapper.ToResponse(winner.Cobro);
            throw new ConflictException("La clave de idempotencia ya se utilizó con otro contenido.");
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException sql && SqlServerErrorCodes.IsConstraintViolation(sql.Number))
        {
            throw new ConflictException("El cobro no cumple las restricciones de integridad de datos.");
        }
        return CobroMapper.ToResponse(cobro);
    }

    public async Task<IReadOnlyList<CobroResponseDto>> GetAsync(CobrosListRequestDto request,
        Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var items = await _cobros.GetAsync(request, usuarioId, esAdministrador, cancellationToken);
        if (request.Id.HasValue && items.Count == 0)
            throw new NotFoundException("Cobro no encontrado.");
        return items.Select(CobroMapper.ToResponse).ToList();
    }

    public async Task<PagedResponseDto<CobroResponseDto>> PageAsync(CobrosListRequestDto request,
        Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        var (total, items) = await _cobros.PageAsync(request, usuarioId, esAdministrador, cancellationToken);
        return PagedResponseDto<CobroResponseDto>.Create(request.Pagina, request.TamanoPagina,
            total, items.Select(CobroMapper.ToResponse).ToList());
    }

    public async Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto,
        Guid usuarioId, bool esAdministrador)
    {
        var items = await _cobros.GetAsync(new CobrosListRequestDto { Id = id }, usuarioId, esAdministrador);
        var cobro = items.SingleOrDefault() ?? throw new NotFoundException("Cobro no encontrado.");
        ConcurrencyVersion.RequireMatch(dto.RowVersion, cobro.RowVersion);
        if (cobro.Estado != EstadoCobro.Pendiente)
            throw new ConflictException("Solo se puede editar un cobro pendiente.");
        if (!dto.Has(nameof(dto.Descripcion)) && !dto.Has(nameof(dto.FechaVencimiento)))
            throw new BusinessException("Debe indicar al menos un campo para actualizar.");
        var descripcion = dto.Has(nameof(dto.Descripcion)) ? dto.Descripcion?.Trim() : cobro.Descripcion;
        var vencimiento = dto.Has(nameof(dto.FechaVencimiento)) ? dto.FechaVencimiento : cobro.FechaVencimiento;
        // Validación del estado final combinado; no se modifica valor, saldo, moneda, cliente ni estado.
        if (string.IsNullOrWhiteSpace(descripcion) || !vencimiento.HasValue || vencimiento.Value == default)
            throw new BusinessException("Descripción y fecha de vencimiento son obligatorias.");
        if (descripcion.Length > 500)
            throw new BusinessException("La descripción admite máximo 500 caracteres.");
        var updated = await _cobros.TryUpdatePendienteAsync(id, usuarioId,
            cobro.RowVersion, descripcion, vencimiento.Value, _clock.GetUtcNow(), esAdministrador);
        if (updated is null)
            throw new ConflictException(ConcurrencyVersion.ConflictMessage);
        return CobroMapper.ToResponse(updated);
    }
}
