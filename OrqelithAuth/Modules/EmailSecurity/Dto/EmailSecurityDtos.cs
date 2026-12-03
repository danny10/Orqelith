using System;
using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Auth.Controllers;

public sealed record EmailVerifyDto(Guid UsuarioId, [param: Required] string Token);
public sealed record ResetRequestDto([param: Required, EmailAddress, StringLength(256)] string Email);
public sealed record ResetConfirmDto(Guid UsuarioId, [param: Required] string Token,
    [param: Required] string NuevaContrasena);
