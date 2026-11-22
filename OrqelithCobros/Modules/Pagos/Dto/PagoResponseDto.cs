using System;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Pagos.Entities;

namespace OrqelithCobros.Modules.Pagos.Dto;

public sealed record PagoResponseDto(
    Guid Id,
    Guid CobroId,
    TipoMovimientoPago TipoMovimiento,
    decimal Monto,
    decimal SaldoAnterior,
    decimal SaldoPosterior,
    EstadoCobro EstadoCobro,
    string MetodoPago,
    string? Referencia,
    string? Observacion,
    DateTimeOffset FechaCreacionUtc);
