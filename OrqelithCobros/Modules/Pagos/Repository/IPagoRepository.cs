using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCobros.Modules.Pagos.Dto;

namespace OrqelithCobros.Modules.Pagos.Repository;

public interface IPagoRepository
{
    Task<Pago?> GetPorIdempotenciaAsync(Guid usuarioId, string clave);
    Task<Cobro> ObtenerCobroAutorizadoAsync(Guid cobroId, Guid usuarioId);
    Task<Pago> RegistrarAsync(Pago pago, bool esPagoTotal, Guid usuarioId);
    Task<(int Total, IReadOnlyList<Pago> Registros)> ObtenerHistorialAsync(Guid cobroId, MovimientosListRequestDto request);

    Task<Cobro> ObtenerCobroAutorizadoAsync(Guid cobroId, Guid usuarioId, bool esAdministrador);
    Task<Pago> RegistrarAsync(Pago pago, bool esPagoTotal, Guid usuarioId, bool esAdministrador);
}
