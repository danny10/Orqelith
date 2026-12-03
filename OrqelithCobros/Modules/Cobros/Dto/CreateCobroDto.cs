using System;
using System.ComponentModel.DataAnnotations;
using OrqelithCobros.Modules.Cobros.Entities;

namespace OrqelithCobros.Modules.Cobros.Dto;

public sealed class CreateCobroDto
{
    [Required]
    public Guid PersonaId
    {
        get; set;
    }
    [Required]
    public TipoCobro TipoCobro
    {
        get; set;
    }
    [Required, StringLength(500, MinimumLength = 3)]
    public string Descripcion { get; set; } = string.Empty;
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal ValorTotal
    {
        get; set;
    }
    [Required, StringLength(3, MinimumLength = 3)]
    public string Moneda { get; set; } = Cobro.DefaultCurrency;
    public DateOnly FechaVencimiento
    {
        get; set;
    }
    internal CreateCobroDto WithAmount(decimal amount)
    {
        var copy = (CreateCobroDto)MemberwiseClone();
        copy.ValorTotal = amount;
        return copy;
    }
}
