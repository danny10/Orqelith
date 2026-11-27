using System;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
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

    public PagoService(IPagoRepository pagos) => _pagos = pagos;

    public Task<PagoResponseDto> RegistrarPagoTotalAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia) =>
        RegistrarAsync(cobroId, dto, usuarioId, claveIdempotencia, esPagoTotal: true);

    public Task<PagoResponseDto> RegistrarAbonoAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia) =>
        RegistrarAsync(cobroId, dto, usuarioId, claveIdempotencia, esPagoTotal: false);

    public Task<PagoResponseDto> RegistrarPagoTotalAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia, bool esAdministrador) =>
        RegistrarAsync(cobroId, dto, usuarioId, claveIdempotencia, esPagoTotal: true, esAdministrador: esAdministrador);

    public Task<PagoResponseDto> RegistrarAbonoAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia, bool esAdministrador) =>
        RegistrarAsync(cobroId, dto, usuarioId, claveIdempotencia, esPagoTotal: false, esAdministrador: esAdministrador);

    private async Task<PagoResponseDto> RegistrarAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia, bool esPagoTotal, bool esAdministrador = false)
    {
        if (cobroId == Guid.Empty || usuarioId == Guid.Empty)
            throw new BusinessException("El cobro y el usuario son obligatorios.");
        claveIdempotencia = IdempotencyKey.Normalize(claveIdempotencia);
        if (dto.Monto <= 0 || dto.Monto > 9999999999999999.99m || decimal.Round(dto.Monto, 2) != dto.Monto)
            throw new BusinessException("El monto debe ser positivo y tener máximo dos decimales.");
        if (string.IsNullOrWhiteSpace(dto.MetodoPago) || dto.MetodoPago.Trim().Length > 30)
            throw new BusinessException("El método de pago es obligatorio y admite máximo 30 caracteres.");
        if (dto.Referencia?.Trim().Length > 120 || dto.Observacion?.Trim().Length > 500)
            throw new BusinessException("Referencia u observación exceden la longitud permitida.");

        var metodo = dto.MetodoPago.Trim().ToUpperInvariant();
        var referencia = string.IsNullOrWhiteSpace(dto.Referencia) ? null : dto.Referencia.Trim();
        var observacion = string.IsNullOrWhiteSpace(dto.Observacion) ? null : dto.Observacion.Trim();

        // La huella incluye cobro, tipo de operación, monto y metadatos, no los tokens de acceso.
        var contenido = JsonSerializer.Serialize(new
        {
            CobroId = cobroId,
            Tipo = esPagoTotal ? "PAGO_TOTAL" : "ABONO",
            Monto = dto.Monto.ToString("F2", CultureInfo.InvariantCulture),
            Metodo = metodo,
            Referencia = referencia,
            Observacion = observacion
        });
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(contenido)));

        var anterior = await _pagos.GetPorIdempotenciaAsync(usuarioId, claveIdempotencia);
        if (anterior is not null)
        {
            if (!string.Equals(anterior.RequestHash, hash, StringComparison.Ordinal))
                throw new ConflictException("Idempotency-Key ya se utilizó para otra solicitud.");
            return PagoMapper.ToResponse(anterior);
        }

        var pago = new Pago
        {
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
            var registrado = esAdministrador
                ? await _pagos.RegistrarAsync(pago, esPagoTotal, usuarioId, true)
                : await _pagos.RegistrarAsync(pago, esPagoTotal, usuarioId);
            return PagoMapper.ToResponse(registrado);
        }
        catch (DbUpdateException ex) when (EsIndiceUnico(ex))
        {
            // En una carrera con la misma clave, otra solicitud puede haber confirmado primero.
            var confirmado = await _pagos.GetPorIdempotenciaAsync(usuarioId, claveIdempotencia);
            if (confirmado is not null && string.Equals(confirmado.RequestHash, hash, StringComparison.Ordinal))
                return PagoMapper.ToResponse(confirmado);
            throw new ConflictException("Idempotency-Key ya se utilizó para otra solicitud.");
        }
        catch (SqlException ex) when (ex.Number == 1205)
        {
            throw new ConflictException("La operación coincidió con otro movimiento. Consulte el saldo antes de reintentar.");
        }
    }

    private static bool EsIndiceUnico(DbUpdateException ex) =>
        ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);

    public Task<SaldoCobroResponseDto> ObtenerSaldoAsync(Guid cobroId, Guid usuarioId, CancellationToken cancellationToken = default) =>
        ObtenerSaldoAsync(cobroId, usuarioId, false, cancellationToken);

    public async Task<SaldoCobroResponseDto> ObtenerSaldoAsync(Guid cobroId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default) =>
        PagoMapper.ToSaldoResponse(esAdministrador
            ? await _pagos.ObtenerCobroAutorizadoAsync(cobroId, usuarioId, true, cancellationToken)
            : await _pagos.ObtenerCobroAutorizadoAsync(cobroId, usuarioId, cancellationToken));

    public Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId, int pagina, int tamanoPagina, CancellationToken cancellationToken = default) =>
        ObtenerHistorialAsync(cobroId, usuarioId, pagina, tamanoPagina, false, cancellationToken);

    public Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId,
        int pagina, int tamanoPagina, bool esAdministrador, CancellationToken cancellationToken = default) =>
        ObtenerHistorialAsync(cobroId, usuarioId,
            new MovimientosListRequestDto
            {
                Pagina = pagina,
                TamanoPagina = tamanoPagina
            }, esAdministrador, cancellationToken);

    public async Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId,
        MovimientosListRequestDto request, bool esAdministrador, CancellationToken cancellationToken = default)
    {
        OrqelithCommon.Dto.PageBounds.Validate(request.Pagina, request.TamanoPagina);
        // Authorization precedes querying the movements; tenant scope remains enforced by the DbContext.
        if (esAdministrador)
            await _pagos.ObtenerCobroAutorizadoAsync(cobroId, usuarioId, true, cancellationToken);
        else
            await _pagos.ObtenerCobroAutorizadoAsync(cobroId, usuarioId, cancellationToken);
        var (total, registros) = await _pagos.ObtenerHistorialAsync(cobroId, request, cancellationToken);
        return new HistorialPagosResponseDto(cobroId, request.Pagina, request.TamanoPagina, total,
            registros.Select(PagoMapper.ToResponse).ToList());
    }
}
