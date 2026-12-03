using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.RegularExpressions;
using OrqelithAuth.Core;
using System.Text.Json.Serialization;
namespace OrqelithAuth.Modules.Users.Dto;

[JsonUnmappedMemberHandlingAttribute(JsonUnmappedMemberHandling.Disallow)]
public sealed class DatosPersonalesDto : IValidatableObject
{
    [Required, StringLength(60)]
    public string? PrimerNombre
    {
        get; set;
    }
    [StringLength(60)]
    public string? SegundoNombre
    {
        get; set;
    }
    [Required, StringLength(60)]
    public string? PrimerApellido
    {
        get; set;
    }
    [StringLength(60)]
    public string? SegundoApellido
    {
        get; set;
    }
    [Required, StringLength(2)]
    public string? PaisDocumento
    {
        get; set;
    }
    [Required, StringLength(20)]
    public string? TipoDocumento
    {
        get; set;
    }
    [Required, StringLength(50)]
    public string? NumeroDocumento
    {
        get; set;
    }
    [StringLength(20)]
    public string? Sexo
    {
        get; set;
    }
    public DateOnly? FechaNacimiento
    {
        get; set;
    }
    [StringLength(2)]
    public string? PaisResidencia
    {
        get; set;
    }
    [StringLength(100)]
    public string? Departamento
    {
        get; set;
    }
    [StringLength(100)]
    public string? Ciudad
    {
        get; set;
    }
    [StringLength(250)]
    public string? Direccion
    {
        get; set;
    }
    [StringLength(30)]
    public string? Telefono
    {
        get; set;
    }
    public string FullName() => string.Join(" ", new[] {
PrimerNombre,
SegundoNombre,
PrimerApellido,
SegundoApellido
}.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));
    public static string NormalizeDocument(string? value) => (value ?? "").Trim().ToUpperInvariant().Replace(" ", "").Replace("-", "").Replace(".", "");
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (FullName().Length > 180)
            yield return new("El nombre completo supera 180 caracteres.");
        if (!RegistrationCatalogs.IsCountry(PaisDocumento))
            yield return new("País de documento inválido.", [nameof(PaisDocumento)]);
        if (TipoDocumento is not ("CC" or "CE" or "PP" or "PPT" or "DNI" or "CURP" or "OTRO"))
            yield return new("Tipo de documento inválido.", [nameof(TipoDocumento)]);
        if (!Regex.IsMatch(NormalizeDocument(NumeroDocumento), "^[A-Z0-9]{1,50}$"))
            yield return new("Número de documento inválido.", [nameof(NumeroDocumento)]);
        if (Sexo is not null and not ("M" or "F" or "OTRO" or "NO_INDICA"))
            yield return new("Sexo inválido.", [nameof(Sexo)]);
        var clock = context.GetService(typeof(TimeProvider)) as TimeProvider ?? TimeProvider.System;
        if (FechaNacimiento is DateOnly date && (date > DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime) || date.Year < 1900))
            yield return new("Fecha de nacimiento inválida.", [nameof(FechaNacimiento)]);
        if (Telefono is not null && !Regex.IsMatch(Telefono, @"^[+0-9 ()\-]{3,30}$"))
            yield return new("Teléfono inválido.", [nameof(Telefono)]);
        if (PaisResidencia is not null && !RegistrationCatalogs.IsCountry(PaisResidencia))
            yield return new("País de residencia inválido.", [nameof(PaisResidencia)]);
    }
}
