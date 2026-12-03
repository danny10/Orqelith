using System;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using OrqelithCommon.Dto;
using OrqelithAuth.Modules.Users.Dto;

namespace OrqelithAuth.Modules.Organizaciones.Dto;

[System.Text.Json.Serialization.JsonUnmappedMemberHandlingAttribute(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public sealed class AltaUsuarioOrganizacionDto : IValidatableObject
{
    [Required, EmailAddress, StringLength(256)] public string Email { get; set; } = "";
    [StringLength(180)]
    public string? NombreCompleto
    {
        get; set;
    }
    // Usuario nuevo: contraseña elegida por el administrador o invitación sin contraseña.
    [StringLength(128, MinimumLength = 12)]
    public string? Password
    {
        get; set;
    }
    public DatosPersonalesDto? DatosPersonales
    {
        get; set;
    }
    [StringLength(128)]
    public string? ConfirmarPassword
    {
        get; set;
    }
    public bool VincularExistente
    {
        get; set;
    }
    public bool EnviarInvitacion { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (VincularExistente && (NombreCompleto is not null || Password is not null || ConfirmarPassword is not null || DatosPersonales is not null || EnviarInvitacion))
            yield return new ValidationResult("Para vincular una cuenta existente solo se admite su correo, sin nombre, contraseña ni invitación.",
                new[] {
nameof(NombreCompleto),
nameof(Password),
nameof(EnviarInvitacion)
});
        if (!VincularExistente)
        {
            if (DatosPersonales is null)
                yield return new ValidationResult("Completa los datos personales.", [nameof(DatosPersonales)]);
            if (Password is null && !EnviarInvitacion)
                yield return new ValidationResult("La contraseña es obligatoria sin invitación.", [nameof(Password)]);
            if (!string.Equals(Password, ConfirmarPassword, StringComparison.Ordinal))
                yield return new ValidationResult("Las contraseñas no coinciden.", [nameof(ConfirmarPassword)]);
        }
    }
}
