using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.MFA.Repository;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;

using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.MFA.Services;

public sealed class MfaService(UserManager<Usuario> users, MfaRepository repository, IAuthService auth, TimeProvider? clock = null) : IMfaService
{
    private async Task<Usuario> CurrentUserAsync(Guid id)
    {
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null || !user.Activo || await users.IsLockedOutAsync(user))
            throw new UnauthorizedAppException("Usuario no disponible.");
        return user;
    }

    private string AccountKey(Usuario user)
    {
        var email = user.Email;
        if (string.IsNullOrWhiteSpace(email))
            throw new UnauthorizedAppException("Usuario no disponible.");
        return users.NormalizeEmail(email.Trim()) ?? email.Trim().ToUpperInvariant();
    }

    private async Task LockAndReloadAsync(Usuario user, string key)
    {
        await repository.LockAccountAsync(key);
        if (!await repository.ReloadAsync(user) || !user.Activo || AccountKey(user) != key || await users.IsLockedOutAsync(user))
            throw new UnauthorizedAppException("Usuario no disponible.");
    }

    private async Task RejectAttemptAsync(Usuario user, IDbContextTransaction transaction, string message)
    {
        if (users.SupportsUserLockout)
        {
            var failed = await users.AccessFailedAsync(user);
            if (!failed.Succeeded)
                throw new BusinessException("No fue posible actualizar los intentos de acceso.");
            if (await users.IsLockedOutAsync(user))
                await auth.LogoutAllAsync(user.Id);
        }
        // The failed attempt must survive the expected 401 response.
        await transaction.CommitAsync();
        throw new UnauthorizedAppException(message);
    }

    public async Task<MfaSetupResponseDto> SetupAsync(Guid id, MfaSetupDto dto)
    {
        var user = await CurrentUserAsync(id);
        var accountKey = AccountKey(user);
        await using var transaction = await repository.BeginChangeAsync();
        await LockAndReloadAsync(user, accountKey);
        if (!await users.CheckPasswordAsync(user, dto.Password))
            await RejectAttemptAsync(user, transaction, "Credenciales inválidas.");
        if (user.TwoFactorEnabled)
            throw new ConflictException("MFA ya está activa.");
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            var result = await users.ResetAuthenticatorKeyAsync(user);
            if (!result.Succeeded)
                throw new BusinessException("No se pudo generar el autenticador.");
            key = await users.GetAuthenticatorKeyAsync(user);
        }
        await transaction.CommitAsync();
        return new(key, "TOTP", 30);
    }

    public Task EnableAsync(Guid id, MfaCodeDto dto, string trace) =>
        ChangeAsync(id, true, null, dto.Codigo, trace);

    public Task DisableAsync(Guid id, MfaDisableDto dto, string trace) =>
        ChangeAsync(id, false, dto.Password, dto.Codigo, trace);

    public async Task<MfaRecoveryCodesResponseDto> GenerateRecoveryCodesAsync(Guid id, MfaRecoveryCodesRequestDto dto, string trace)
    {
        var user = await CurrentUserAsync(id);
        var accountKey = AccountKey(user);
        await using var transaction = await repository.BeginChangeAsync();
        await LockAndReloadAsync(user, accountKey);
        if (!user.TwoFactorEnabled)
            throw new ConflictException("MFA debe estar activa.");
        if (!await users.CheckPasswordAsync(user, dto.Password) ||
            !await MfaCredentialService.ConsumeTotpAsync(users, user, dto.Codigo, clock))
            await RejectAttemptAsync(user, transaction, "Credenciales o segundo factor inválidos.");
        var codes = await MfaCredentialService.GenerateRecoveryCodesAsync(users, user);
        await repository.SaveChangeAsync(new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            ActorId = user.Id,
            Accion = "MFA_RECOVERY_CODES_GENERATED",
            TransactionId = trace
        });
        await transaction.CommitAsync();
        return new(codes);
    }

    private async Task ChangeAsync(Guid id, bool enabled, string? password, string code, string trace)
    {
        var user = await CurrentUserAsync(id);
        var accountKey = AccountKey(user);
        await using var transaction = await repository.BeginChangeAsync();
        await LockAndReloadAsync(user, accountKey);
        if (!enabled && await users.IsInRoleAsync(user, CompanyRoles.AdministradorGlobal))
            throw new ForbiddenAppException("MFA es obligatorio para el Administrador Global.");
        if (user.TwoFactorEnabled == enabled)
            throw new ConflictException(enabled ? "MFA ya está activa." : "MFA ya está desactivada.");
        if (enabled)
        {
            if (!await MfaCredentialService.ConsumeTotpAsync(users, user, code, clock))
                await RejectAttemptAsync(user, transaction, "Código inválido.");
        }
        else if (!await users.CheckPasswordAsync(user, password!) ||
                 !await MfaCredentialService.ConsumeTotpAsync(users, user, code, clock))
            await RejectAttemptAsync(user, transaction, "Credenciales o segundo factor inválidos.");

        if (!enabled)
        {
            user.MfaReplayState = null;
            user.MfaRecoveryHashes = null;
        }
        var result = await users.SetTwoFactorEnabledAsync(user, enabled);
        if (!result.Succeeded)
            throw new BusinessException("No fue posible actualizar MFA.");
        if (!enabled)
        {
            var reset = await users.ResetAuthenticatorKeyAsync(user);
            if (!reset.Succeeded)
                throw new BusinessException("No fue posible invalidar el autenticador anterior.");
        }
        await auth.LogoutAllAsync(user.Id);
        await repository.SaveChangeAsync(new AuditEvent
        {
            CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(),
            ActorId = user.Id,
            Accion = enabled ? "MFA_ACTIVADA" : "MFA_DESACTIVADA",
            TransactionId = trace
        });
        await transaction.CommitAsync();
    }
}
