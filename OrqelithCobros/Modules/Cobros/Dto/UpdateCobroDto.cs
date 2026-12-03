using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using OrqelithCommon.Dto;

namespace OrqelithCobros.Modules.Cobros.Dto;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class UpdateCobroDto : IValidatableObject
{
    private readonly HashSet<string> _present = new();
    private string? _descripcion;
    private DateOnly? _fechaVencimiento;

    [JsonRequired, Required, MinLength(8), MaxLength(8)]
    public byte[]? RowVersion
    {
        get; set;
    }

    [StringLength(500, MinimumLength = 3)]
    public string? Descripcion
    {
        get => _descripcion;
        set => PatchFields.Set(_present, ref _descripcion, value);
    }

    public DateOnly? FechaVencimiento
    {
        get => _fechaVencimiento;
        set => PatchFields.Set(_present, ref _fechaVencimiento, value);
    }

    public bool Has(string fieldName) => _present.Contains(fieldName);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in PatchFields.Validate(_present, (nameof(Descripcion), Descripcion)))
            yield return result;
        if (Has(nameof(FechaVencimiento)) && (!FechaVencimiento.HasValue || FechaVencimiento.Value == default))
            yield return new ValidationResult("La fecha de vencimiento es obligatoria cuando se envía.", new[] { nameof(FechaVencimiento) });
    }
}
