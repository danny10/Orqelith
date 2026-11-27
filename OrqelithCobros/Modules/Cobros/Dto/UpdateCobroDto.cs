using System;
using System.ComponentModel.DataAnnotations;

namespace OrqelithCobros.Modules.Cobros.Dto;

public sealed class UpdateCobroDto
{
    [Required, StringLength(500, MinimumLength = 3)]
    public string Descripcion { get; set; } = string.Empty;
    public DateOnly FechaVencimiento
    {
        get; set;
    }
}
