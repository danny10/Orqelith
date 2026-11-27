using System.ComponentModel.DataAnnotations;

namespace OrqelithCobros.Modules.Pagos.Dto;

public sealed class RegistrarPagoDto
{
    [Range(typeof(decimal), "0.01", "9999999999999999.99")]
    public decimal Monto
    {
        get; set;
    }

    [Required, StringLength(30, MinimumLength = 2)]
    public string MetodoPago { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? Referencia
    {
        get; set;
    }

    [MaxLength(500)]
    public string? Observacion
    {
        get; set;
    }
}
