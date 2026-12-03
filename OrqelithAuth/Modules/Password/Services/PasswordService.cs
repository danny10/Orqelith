using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Password.Repository;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Password.Services;

public enum PasswordChangeOutcome
{
    Unauthorized, IncorrectPassword, Locked, Changed
}

public sealed class PasswordService(UserManager<Usuario> users, PasswordRepository repository, IAuthService auth, TimeProvider? clock = null) : IPasswordService
{
    public void Validate(ChangePasswordDto dto)
    {
        if (!string.Equals(dto.NuevaContrasena, dto.ConfirmarContrasena, StringComparison.Ordinal))
            throw new BusinessException("Las contraseñas no coinciden.");
        if (string.Equals(dto.NuevaContrasena, dto.ContrasenaActual, StringComparison.Ordinal))
            throw new BusinessException("La nueva contraseña debe ser diferente de la actual.");
    }

    public async Task<PasswordChangeOutcome> ChangeAsync(ChangePasswordDto dto, ClaimsPrincipal actor, string trace)
    {
        if (!Guid.TryParse(actor.FindFirst("sid")?.Value, out var sid))
            return PasswordChangeOutcome.Unauthorized;
        var id = actor.RequiredUserId();
        var email = actor.FindFirst(ClaimTypes.Email)?.Value;
        if (string.IsNullOrWhiteSpace(email))
            return PasswordChangeOutcome.Unauthorized;
        await using var tx = await repository.BeginChangeAsync();
        await repository.LockAccountAsync(users.NormalizeEmail(email) ?? email.ToUpperInvariant());
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null)
            return PasswordChangeOutcome.Unauthorized;
        await repository.ReloadAsync(user);
        if (!user.Activo || (users.SupportsUserLockout && await users.IsLockedOutAsync(user)) ||
            !await auth.IsSessionActiveAsync(id, sid) ||
            user.CambioContrasenaPendiente != PasswordChangeRestriction.IsRequired(actor))
            return PasswordChangeOutcome.Unauthorized;
        var result = await users.ChangePasswordAsync(user, dto.ContrasenaActual, dto.NuevaContrasena);
        if (!result.Succeeded)
        {
            if (!result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.PasswordMismatch)))
                throw new BusinessException("La nueva contraseña no cumple la política de seguridad o la cuenta fue modificada. Revisa los requisitos e intenta nuevamente.");
            if (users.SupportsUserLockout)
            {
                var failed = await users.AccessFailedAsync(user);
                if (!failed.Succeeded)
                    throw new BusinessException("No fue posible actualizar los intentos de acceso.");
                if (await users.IsLockedOutAsync(user))
                {
                    await auth.LogoutAllAsync(id);
                    await tx.CommitAsync();
                    return PasswordChangeOutcome.Locked;
                }
            }
            await tx.CommitAsync();
            return PasswordChangeOutcome.IncorrectPassword;
        }
        var wasPending = user.CambioContrasenaPendiente;
        user.CambioContrasenaPendiente = false;
        user.AccessFailedCount = 0;
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new ConflictException("La cuenta cambió; vuelve a iniciar sesión.");
        await auth.LogoutAllAsync(id);
        await repository.SaveAuditAsync(new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            ActorId = id,
            Entidad = "Usuario",
            EntidadId = id.ToString(),
            Accion = wasPending ? "CONTRASENA_INICIAL_CAMBIADA" : "CONTRASENA_CAMBIADA",
            TransactionId = trace
        });
        await tx.CommitAsync();
        return PasswordChangeOutcome.Changed;
    }
}
