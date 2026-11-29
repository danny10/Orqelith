using System;
using System.ComponentModel.DataAnnotations;

namespace OrqelithCobros.Modules.Cobros.Dto;

public sealed class UpdateCobroDto
{
    [Required, MinLength(8), MaxLength(8)]
    public byte[]? RowVersion
    {
        get; set;
    }

    [Required, StringLength(500, MinimumLength = 3)]
    public string Descripcion { get; set; } = string.Empty;
    public DateOnly FechaVencimiento
    {
        get; set;
    }
}
