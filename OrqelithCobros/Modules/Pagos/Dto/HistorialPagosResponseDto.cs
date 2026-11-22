using System;
using System.Collections.Generic;

namespace OrqelithCobros.Modules.Pagos.Dto;

public sealed record HistorialPagosResponseDto(
    Guid CobroId,
    int Pagina,
    int TamanoPagina,
    int TotalRegistros,
    IReadOnlyList<PagoResponseDto> Movimientos);
