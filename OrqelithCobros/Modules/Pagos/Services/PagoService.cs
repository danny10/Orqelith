using OrqelithCobros.Core;
using OrqelithCommon.Helpers;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Pagos.Mapper;
using OrqelithCobros.Modules.Pagos.Repository;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

namespace OrqelithCobros.Modules.Pagos.Services;

public sealed class PagoService : IPagoService
{
    private readonly IPagoRepository _pagos;
    private readonly TimeProvider _clock;
    public PagoService(IPagoRepository pagos, TimeProvider? clock = null)
    {
        _pagos = pagos;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<PagoResponseDto> RegistrarAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId,
        string claveIdempotencia, bool esPagoTotal, bool esAdministrador)
    {
        if (cobroId == Guid.Empty || usuarioId == Guid.Empty)
            throw new BusinessException("El cobro y el usuario son obligatorios.");
        claveIdempotencia = IdempotencyKey.Normalize(claveIdempotencia);
        if (!FinancialAmounts.IsValid(dto.Monto))
            throw new BusinessException("El monto debe ser positivo y tener máximo dos decimales.");
        if (string.IsNullOrWhiteSpace(dto.MetodoPago) || dto.MetodoPago.Trim().Length > 30)
            throw new BusinessException("El método de pago es obligatorio y admite máximo 30 caracteres.");
        if (dto.Referencia?.Trim().Length > 120 || dto.Observacion?.Trim().Length > 500)
            throw new BusinessException("Referencia u observación exceden la longitud permitida.");

        var metodo = dto.MetodoPago.Trim().ToUpperInvariant();
        var referencia = string.IsNullOrWhiteSpace(dto.Referencia) ? null : dto.Referencia.Trim();
        var observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();

        // Mantener exactamente la huella original para no invalidar claves existentes.
        var hash = FinancialRequestHash.Compute(new
        {
            CobroId = cobroId,
            Tipo = esPagoTotal ? "PAGO_TOTAL" : "ABONO",
            Monto = dto.Monto.ToString("F2", CultureInfo.InvariantCulture),
            Metodo = metodo,
            Referencia = referencia,
            Observacion = observacion
        });

        var anterior = await _pagos.GetPorIdempotenciaAsync(usuarioId, claveIdempotencia);
        if (anterior is not null)
            return await ReplayAsync(anterior, hash, cobroId, usuarioId, esAdministrador);

        var pago = new Pago
        {
            FechaCreacionUtc = _clock.GetUtcNow(),
            CobroId = cobroId,
            UsuarioId = usuarioId,
            ClaveIdempotencia = claveIdempotencia,
            RequestHash = hash,
            Monto = dto.Monto,
            MetodoPago = metodo,
            Referencia = referencia,
            Observacion = observacion
        };

        try
        {
            var registrado = await _pagos.RegistrarAsync(pago, esPagoTotal, usuarioId, esAdministrador);
            return PagoMapper.ToResponse(registrado);
        }
        catch (DbUpdateException ex) when (EsIndiceUnico(ex))
        {
            var confirmado = await _pagos.GetPorIdempotenciaAsync(usuarioId, claveIdempotencia);
            if (confirmado is not null)
                return await ReplayAsync(confirmado, hash, cobroId, usuarioId, esAdministrador);
            throw new ConflictException("Idempotency-Key ya se utilizó para otra solicitud.");
        }
        catch (SqlException ex) when (SqlServerErrorCodes.IsDeadlock(ex.Number))
        {
            throw new ConflictException("La operación coincidió con otro movimiento. Consulte el saldo antes de reintentar.");
        }
    }

    private async Task<PagoResponseDto> ReplayAsync(Pago payment, string hash, Guid cobroId,
        Guid usuarioId, bool esAdministrador)
    {
        if (payment.CobroId != cobroId || !string.Equals(payment.RequestHash, hash, StringComparison.Ordinal))
            throw new ConflictException("Idempotency-Key ya se utilizó para otra solicitud.");
        // A previously authorized operation does not grant permanent access to its resource.
        await _pagos.ObtenerCobroAutorizadoAsync(cobroId, usuarioId, esAdministrador);
        return PagoMapper.ToResponse(payment);
    }

    private static bool EsIndiceUnico(DbUpdateException ex) =>
        ex.InnerException is SqlException sql && SqlServerErrorCodes.IsUniqueViolation(sql.Number);

    public async Task<SaldoCobroResponseDto> ObtenerSaldoAsync(Guid cobroId, Guid usuarioId,
        bool esAdministrador, CancellationToken cancellationToken = default) =>
        PagoMapper.ToSaldoResponse(await _pagos.ObtenerCobroAutorizadoAsync(cobroId, usuarioId, esAdministrador, cancellationToken));

    public async Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId,
        MovimientosListRequestDto request, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        OrqelithCommon.Dto.PageBounds.Validate(request.Pagina, request.TamanoPagina);
        await _pagos.ObtenerCobroAutorizadoAsync(cobroId, usuarioId, esAdministrador, cancellationToken);
        var (total, registros) = await _pagos.ObtenerHistorialAsync(cobroId, request, cancellationToken);
        return new HistorialPagosResponseDto(cobroId, request.Pagina, request.TamanoPagina, total,
            registros.Select(PagoMapper.ToResponse).ToList());
    }
}
