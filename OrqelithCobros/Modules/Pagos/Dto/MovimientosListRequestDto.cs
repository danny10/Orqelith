using System;
using OrqelithCobros.Modules.Pagos.Entities;
using OrqelithCommon.Dto;

namespace OrqelithCobros.Modules.Pagos.Dto;

public sealed class MovimientosListRequestDto : ListRequestDto
{
    public TipoMovimientoPago? TipoMovimiento
    {
        get; set;
    }
    public string? MetodoPago
    {
        get; set;
    }
    public decimal? MontoMinimo
    {
        get; set;
    }
    public decimal? MontoMaximo
    {
        get; set;
    }
    public DateTimeOffset? DesdeUtc
    {
        get; set;
    }
    public DateTimeOffset? HastaUtc
    {
        get; set;
    }
}
