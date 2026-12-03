using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithCobros.Modules.Pagos.Rules;

// Reglas puras del módulo Pagos; se evalúan sobre el saldo leído dentro de la transacción.
internal static class PagoRules
{
    internal static void ValidateBalance(Cobro cobro, decimal monto, bool esPagoTotal)
    {
        if (!FinancialAmounts.IsValid(monto))
            throw new BusinessException("El monto debe ser positivo y tener máximo dos decimales.");
        if (cobro.Estado == EstadoCobro.Anulado)
            throw new ConflictException("No se pueden recibir pagos de un cobro anulado.");
        if (cobro.Estado == EstadoCobro.Pagado || cobro.SaldoPendiente <= 0)
            throw new ConflictException("El cobro ya está completamente pagado.");
        if (cobro.Estado != EstadoCobro.Pendiente && cobro.Estado != EstadoCobro.Parcial)
            throw new ConflictException("El cobro no permite registrar pagos.");
        if (monto > cobro.SaldoPendiente)
            throw new ConflictException("El monto supera el saldo pendiente.");
        if (esPagoTotal && monto != cobro.SaldoPendiente)
            throw new ConflictException("El pago total debe coincidir con el saldo pendiente actual.");
        if (!esPagoTotal && monto >= cobro.SaldoPendiente)
            throw new ConflictException("El abono debe ser menor al saldo pendiente. Para liquidar, utilice pagos.");
    }
}
