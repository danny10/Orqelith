using System;

namespace OrqelithCommon.Events;

// Contrato de integración v1. No contiene datos personales, referencias ni credenciales.
// Los importes son decimales; un consumidor financiero no debe convertirlos a punto flotante.
public sealed record PaymentRecordedV1(
    Guid PaymentId,
    Guid ChargeId,
    string Movement,
    string Currency,
    decimal Amount,
    decimal PreviousBalance,
    decimal RemainingBalance)
{
    public const string EventType = "payment.recorded.v1";
    public const string Total = "total";
    public const string Partial = "partial";
}
