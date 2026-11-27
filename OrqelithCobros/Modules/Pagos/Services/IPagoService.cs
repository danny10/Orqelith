using System;
using System.Threading;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Pagos.Dto;

namespace OrqelithCobros.Modules.Pagos.Services;

public interface IPagoService
{
    Task<PagoResponseDto> RegistrarPagoTotalAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia);
    Task<PagoResponseDto> RegistrarAbonoAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia);
    Task<SaldoCobroResponseDto> ObtenerSaldoAsync(Guid cobroId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId, int pagina, int tamanoPagina, CancellationToken cancellationToken = default);

    Task<PagoResponseDto> RegistrarPagoTotalAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia, bool esAdministrador);
    Task<PagoResponseDto> RegistrarAbonoAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia, bool esAdministrador);
    Task<SaldoCobroResponseDto> ObtenerSaldoAsync(Guid cobroId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId, int pagina, int tamanoPagina, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId, MovimientosListRequestDto request, bool esAdministrador, CancellationToken cancellationToken = default);
}
