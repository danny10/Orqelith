using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Dto;
using OrqelithCobros.Modules.Pagos.Entities;

namespace OrqelithCobros.Modules.Pagos.Mapper;

public static class PagoMapper
{
    public static PagoResponseDto ToResponse(Pago pago) => new(
        pago.Id,
        pago.CobroId,
        pago.TipoMovimiento,
        pago.Monto,
        pago.SaldoAnterior,
        pago.SaldoPosterior,
        pago.TipoMovimiento == TipoMovimientoPago.PagoTotal ? EstadoCobro.Pagado : EstadoCobro.Parcial,
        pago.MetodoPago,
        pago.Referencia,
        pago.Observacion,
        pago.FechaCreacionUtc);

    public static SaldoCobroResponseDto ToSaldoResponse(Cobro cobro) => new(
        cobro.Id,
        cobro.Moneda,
        cobro.ValorTotal,
        cobro.ValorTotal - cobro.SaldoPendiente,
        cobro.SaldoPendiente,
        cobro.Estado);
}
