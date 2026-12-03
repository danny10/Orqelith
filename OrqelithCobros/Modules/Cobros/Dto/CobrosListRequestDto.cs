using System;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCommon.Dto;

namespace OrqelithCobros.Modules.Cobros.Dto;

public sealed class CobrosListRequestDto : ListRequestDto
{
    public Guid? Id
    {
        get; set;
    }
    public Guid? PersonaId
    {
        get; set;
    }
    public string? Texto
    {
        get; set;
    }
    public EstadoCobro? Estado
    {
        get; set;
    }
    public TipoCobro? TipoCobro
    {
        get; set;
    }
    public decimal? ValorMinimo
    {
        get; set;
    }
    public decimal? ValorMaximo
    {
        get; set;
    }
    public DateOnly? VencimientoDesde
    {
        get; set;
    }
    public DateOnly? VencimientoHasta
    {
        get; set;
    }
}
