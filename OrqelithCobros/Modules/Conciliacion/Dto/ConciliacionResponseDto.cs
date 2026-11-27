using System;
using System.Collections.Generic;

namespace OrqelithCobros.Modules.Conciliacion.Dto;

public sealed record HallazgoConciliacionDto(string Codigo, Guid? PagoId = null);

// No expone claves de idempotencia, referencias, observaciones ni payloads internos.
public sealed record ConciliacionResponseDto(
    Guid CobroId, string Moneda, decimal ValorTotal, decimal SaldoRegistrado,
    decimal TotalMovimientos, decimal SaldoCalculado, int Movimientos,
    int EventosPendientes, int EventosMarcadosPublicados, int EventosSinRegistro,
    bool LibroConsistente, bool EventosValidos, bool RequiereRevision,
    IReadOnlyList<HallazgoConciliacionDto> Hallazgos);
