using System;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
namespace OrqelithAuth.Modules.Auth.Controllers;

public sealed record ChangePasswordDto(
    [param: Required, StringLength(1024)] string ContrasenaActual,
    [param: Required, StringLength(128, MinimumLength = 12)] string NuevaContrasena,
    [param: Required, StringLength(128)] string ConfirmarContrasena);

[ApiController, Authorize, Route("api/auth/password"), EnableRateLimiting("auth-public")]
public sealed class PasswordController(UserManager<Usuario> users, AuthDbContext db,
    IAuthService auth, BrowserSessionTransport transport) : ControllerBase
{
    [HttpPost("change")]
    public async Task<IActionResult> Change(ChangePasswordDto dto)
    {
        if (!string.Equals(dto.NuevaContrasena, dto.ConfirmarContrasena, StringComparison.Ordinal))
            throw new BusinessException("Las contraseñas no coinciden.");
        if (string.Equals(dto.NuevaContrasena, dto.ContrasenaActual, StringComparison.Ordinal))
            throw new BusinessException("La nueva contraseña debe ser diferente de la actual.");
        var handle = transport.ReadHandle(HttpContext);
        if (!Guid.TryParse(User.FindFirst("sid")?.Value, out var sid))
            return Unauthorized();
        var id = User.RequiredUserId();
        var email = User.FindFirst(ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(email))
            return Unauthorized();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await AccountSecurityLock.AcquireAsync(db, users.NormalizeEmail(email) ?? email.ToUpperInvariant());
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null)
            return Unauthorized();
        // Jwt validation may already have tracked this account in the request scope.
        await db.Entry(user).ReloadAsync();
        if (!user.Activo || (users.SupportsUserLockout && await users.IsLockedOutAsync(user)) ||
            !await auth.IsSessionActiveAsync(id, sid) ||
            user.CambioContrasenaPendiente != PasswordChangeRestriction.IsRequired(User))
            return Unauthorized();
        var result = await users.ChangePasswordAsync(user, dto.ContrasenaActual, dto.NuevaContrasena);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
            {
                if (users.SupportsUserLockout)
                {
                    var failed = await users.AccessFailedAsync(user);
                    if (!failed.Succeeded)
                        throw new BusinessException("No fue posible actualizar los intentos de acceso.");
                    if (await users.IsLockedOutAsync(user))
                    {
                        await auth.LogoutAllAsync(id);
                        await tx.CommitAsync();
                        transport.Clear(HttpContext, handle);
                        return Unauthorized(new ProblemDetails
                        {
                            Status = 401,
                            Title = "Cuenta temporalmente bloqueada."
                        });
                    }
                }
                await tx.CommitAsync();
                // 400, not 401: a wrong current password must not trigger a refresh/replay.
                return BadRequest(new ProblemDetails
                {
                    Status = 400,
                    Title = "La contraseña actual es incorrecta.",
                    Detail = "La contraseña actual es incorrecta."
                });
            }
            throw new BusinessException("La nueva contraseña no cumple la política de seguridad o la cuenta fue modificada. Revisa los requisitos e intenta nuevamente.");
        }
        var wasPending = user.CambioContrasenaPendiente;
        user.CambioContrasenaPendiente = false;
        user.AccessFailedCount = 0;
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new ConflictException("La cuenta cambió; vuelve a iniciar sesión.");
        await auth.LogoutAllAsync(id);
        db.EventosAuditoria.Add(new AuditEvent
        {
            ActorId = id,
            Entidad = "Usuario",
            EntidadId = id.ToString(),
            Accion = wasPending ? "CONTRASENA_INICIAL_CAMBIADA" : "CONTRASENA_CAMBIADA",
            TransactionId = HttpContext.TraceIdentifier
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        transport.Clear(HttpContext, handle);
        return NoContent();
    }
}
