using System;
using OrqelithCobros.Modules.Cobros.Entities;

namespace OrqelithCobros.Modules.Pagos.Dto;

public sealed record SaldoCobroResponseDto(
    Guid CobroId,
    string Moneda,
    decimal ValorTotal,
    decimal TotalPagado,
    decimal SaldoPendiente,
    EstadoCobro Estado);
