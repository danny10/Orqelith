using System;
using System.Threading;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Pagos.Dto;

namespace OrqelithCobros.Modules.Pagos.Services;

public interface IPagoService
{
    Task<PagoResponseDto> RegistrarAsync(Guid cobroId, RegistrarPagoDto dto, Guid usuarioId, string claveIdempotencia, bool esPagoTotal, bool esAdministrador);
    Task<SaldoCobroResponseDto> ObtenerSaldoAsync(Guid cobroId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<HistorialPagosResponseDto> ObtenerHistorialAsync(Guid cobroId, Guid usuarioId, MovimientosListRequestDto request, bool esAdministrador, CancellationToken cancellationToken = default);
}
