using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Auth.Controllers;

public sealed record ChangePasswordDto(
    [param: Required, StringLength(1024)] string ContrasenaActual,
    [param: Required, StringLength(128, MinimumLength = 12)] string NuevaContrasena,
    [param: Required, StringLength(128)] string ConfirmarContrasena);
