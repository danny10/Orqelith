using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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
using OrqelithCommon.Security;

namespace OrqelithCobros.Modules.Cobros.Services;

public sealed class CobroService : ICobroService
{
    private readonly ICobroRepository _cobros;
    private readonly IIdempotencyRepository _idempotency;
    private readonly IClientesApiClient _clientes;
    private readonly IModuleAdmission _admission;
    public CobroService(ICobroRepository cobros, IIdempotencyRepository idempotency, IClientesApiClient clientes, IModuleAdmission admission)
    {
        _cobros = cobros;
        _idempotency = idempotency;
        _clientes = clientes;
        _admission = admission;
    }

    public async Task<CobroResponseDto> CreateAsync(CreateCobroDto dto, Guid usuarioId, string idempotencyKey)
    {
        idempotencyKey = IdempotencyKey.Normalize(idempotencyKey);
        if (dto.PersonaId == Guid.Empty || dto.FechaVencimiento == default ||
            dto.ValorTotal <= 0 || decimal.Round(dto.ValorTotal, 2) != dto.ValorTotal)
            throw new BusinessException("Verifique el cliente, el vencimiento y el valor (máximo dos decimales).");
        if (string.IsNullOrWhiteSpace(dto.Descripcion) || !string.Equals(dto.Moneda, "COP", StringComparison.OrdinalIgnoreCase))
            throw new BusinessException("La descripción es obligatoria y la moneda admitida en esta fase es COP.");
        if (dto.TipoCobro is not (TipoCobro.Individual or TipoCobro.Empresarial))
            throw new BusinessException("Tipo de cobro inválido.");
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(dto))));
        var existing = await _idempotency.GetAsync(usuarioId, idempotencyKey);
        if (existing is not null)
        {
            if (existing.RequestHash != hash)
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
        await _cobros.AddAsync(cobro);
        await _idempotency.AddAsync(new IdempotencyRecord
        {
            UsuarioId = usuarioId,
            Clave = idempotencyKey,
            RequestHash = hash,
            CobroId = cobro.Id,
            Cobro = cobro
        });
        try
        {
            await _cobros.SaveChangesAsync();
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627))
        {
            // Una solicitud concurrente pudo haber confirmado primero el mismo cobro.
            var winner = await _idempotency.GetAsync(usuarioId, idempotencyKey);
            if (winner is not null && winner.RequestHash == hash)
                return CobroMapper.ToResponse(winner.Cobro);
            throw new ConflictException("La clave de idempotencia ya se utilizó con otro contenido.");
        }
        return CobroMapper.ToResponse(cobro);
    }

    public Task<CobroResponseDto> GetByIdAsync(Guid id, Guid usuarioId, CancellationToken cancellationToken = default) =>
        GetByIdAsync(id, usuarioId, false, cancellationToken);

    public async Task<CobroResponseDto> GetByIdAsync(Guid id, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        CobroMapper.ToResponse((esAdministrador
            ? await _cobros.GetByIdAsync(id, usuarioId, true, cancellationToken)
            : await _cobros.GetByIdAsync(id, usuarioId, cancellationToken))
            ?? throw new NotFoundException("Cobro no encontrado."));

    public Task<IReadOnlyList<CobroResponseDto>> GetByPersonaAsync(Guid personaId, Guid usuarioId, CancellationToken cancellationToken = default) =>
        GetByPersonaAsync(personaId, usuarioId, false, cancellationToken);

    public async Task<IReadOnlyList<CobroResponseDto>> GetByPersonaAsync(Guid personaId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        (esAdministrador
            ? await _cobros.GetByPersonaAsync(personaId, usuarioId, true, cancellationToken)
            : await _cobros.GetByPersonaAsync(personaId, usuarioId, cancellationToken))
        .Select(CobroMapper.ToResponse).ToList();

    public async Task<OrqelithCommon.Dto.PagedResponseDto<CobroResponseDto>> PageByPersonaAsync(
        CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        OrqelithCommon.Dto.PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var (total, items) = await _cobros.PageByPersonaAsync(request, usuarioId, esAdministrador, cancellationToken);
        return OrqelithCommon.Dto.PagedResponseDto<CobroResponseDto>.Create(request.Pagina, request.TamanoPagina,
            total, items.Select(CobroMapper.ToResponse).ToList());
    }

    public Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto, Guid usuarioId) =>
        UpdateAsync(id, dto, usuarioId, false);

    public async Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto,
        Guid usuarioId, bool esAdministrador)
    {
        var cobro = (esAdministrador
            ? await _cobros.GetByIdAsync(id, usuarioId, true)
            : await _cobros.GetByIdAsync(id, usuarioId))
            ?? throw new NotFoundException("Cobro no encontrado.");
        if (cobro.Estado != EstadoCobro.Pendiente)
            throw new ConflictException("Solo se puede editar un cobro pendiente.");
        if (dto.FechaVencimiento == default || string.IsNullOrWhiteSpace(dto.Descripcion))
            throw new BusinessException("Descripción y fecha de vencimiento son obligatorias.");
        var descripcion = dto.Descripcion.Trim();
        if (descripcion.Length > 500)
            throw new BusinessException("La descripción admite máximo 500 caracteres.");

        var updated = esAdministrador
            ? await _cobros.TryUpdatePendienteAsync(id, usuarioId,
                descripcion, dto.FechaVencimiento, DateTimeOffset.UtcNow, true)
            : await _cobros.TryUpdatePendienteAsync(id, usuarioId,
                descripcion, dto.FechaVencimiento, DateTimeOffset.UtcNow);
        if (!updated)
            throw new ConflictException("El cobro cambió de estado. Consulte su estado antes de modificarlo.");

        return CobroMapper.ToResponse((esAdministrador
            ? await _cobros.GetByIdAsync(id, usuarioId, true)
            : await _cobros.GetByIdAsync(id, usuarioId))
            ?? throw new NotFoundException("Cobro no encontrado."));
    }
}
