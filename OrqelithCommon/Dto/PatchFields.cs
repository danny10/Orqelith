using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;

namespace OrqelithCommon.Dto;

public static class PatchFields
{
    public static void Set<T>(HashSet<string> present, ref T field, T value,
        [CallerMemberName] string name = "")
    {
        field = value;
        present.Add(name);
    }

    public static IEnumerable<ValidationResult> Validate(HashSet<string> present,
        params (string Name, string? Value)[] requiredTextFields)
    {
        if (present.Count == 0)
            yield return new ValidationResult("Debe indicar al menos un campo para actualizar.");
        foreach (var (name, value) in requiredTextFields)
            if (present.Contains(name) && string.IsNullOrWhiteSpace(value))
                yield return new ValidationResult($"{name} es obligatorio cuando se envía.", new[] { name });
    }
}
