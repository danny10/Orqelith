using System;
using System.Data;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Auth.Services;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using OrqelithCommon.Exceptions;
namespace OrqelithAuth.Modules.Auth.Controllers;

public sealed record MfaSetupDto([param: Required] string Password);
public sealed record MfaCodeDto([param: Required, RegularExpression("^[0-9]{6}$")] string Codigo);
public sealed record MfaDisableDto([param: Required] string Password,
    [param: Required, RegularExpression("^[0-9]{6}$")] string Codigo);
[ApiController]
[Route("api/auth/mfa")]
[Authorize]
[EnableRateLimiting("auth-public")]
public sealed class MfaController : ControllerBase
{
    private readonly UserManager<Usuario> _users;
    private readonly AuthDbContext _db;
    private readonly IAuthService _auth;
    private readonly BrowserSessionTransport _transport;
    public MfaController(UserManager<Usuario> users, AuthDbContext db, IAuthService auth, BrowserSessionTransport transport)
    {
        _users = users;
        _db = db;
        _auth = auth;
        _transport = transport;
    }

    private async Task<Usuario> CurrentUser()
    {
        var user = await _users.FindByIdAsync(User.RequiredUserId().ToString());
        if (user is null || !user.Activo || await _users.IsLockedOutAsync(user))
            throw new UnauthorizedAppException("Usuario no disponible.");
        return user;
    }

    private async Task CompleteChange(Usuario user, bool enabled)
    {
        var result = await _users.SetTwoFactorEnabledAsync(user, enabled);
        if (!result.Succeeded)
            throw new BusinessException("No fue posible actualizar MFA.");
        if (!enabled)
        {
            var reset = await _users.ResetAuthenticatorKeyAsync(user);
            if (!reset.Succeeded)
                throw new BusinessException("No fue posible invalidar el autenticador anterior.");
        }
        await _auth.LogoutAllAsync(user.Id);
        _db.EventosAuditoria.Add(new AuditEvent
        {
            ActorId = user.Id,
            Accion = enabled ? "MFA_ACTIVADA" : "MFA_DESACTIVADA",
            TransactionId = HttpContext.TraceIdentifier
        });
        await _db.SaveChangesAsync();
    }

    [HttpPost("setup")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Setup(MfaSetupDto dto)
    {
        var user = await CurrentUser();
        if (!await _users.CheckPasswordAsync(user, dto.Password))
            throw new UnauthorizedAppException("Credenciales inválidas.");
        if (user.TwoFactorEnabled)
            throw new ConflictException("MFA ya está activa.");
        var key = await _users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            var result = await _users.ResetAuthenticatorKeyAsync(user);
            if (!result.Succeeded)
                throw new BusinessException("No se pudo generar el autenticador.");
            key = await _users.GetAuthenticatorKeyAsync(user);
        }
        // La clave solo se devuelve al titular autenticado por contraseña; nunca se registra en logs.
        return Ok(new
        {
            secret = key,
            algoritmo = "TOTP",
            intervaloSegundos = 30
        });
    }
    [HttpPost("enable")]
    public async Task<IActionResult> Enable(MfaCodeDto dto)
    {
        var handle = _transport.ReadHandle(HttpContext);
        if (handle is not null)
            _transport.RequireRefresh(HttpContext, handle);
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await CurrentUser();
        if (user.TwoFactorEnabled)
            throw new ConflictException("MFA ya está activa.");
        if (!await _users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, dto.Codigo))
            throw new UnauthorizedAppException("Código inválido.");
        await CompleteChange(user, true);
        await transaction.CommitAsync();
        _transport.Clear(HttpContext, handle);
        return NoContent();
    }

    [HttpPost("disable")]
    public async Task<IActionResult> Disable(MfaDisableDto dto)
    {
        var handle = _transport.ReadHandle(HttpContext);
        if (handle is not null)
            _transport.RequireRefresh(HttpContext, handle);
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await CurrentUser();
        if (await _users.IsInRoleAsync(user, global::OrqelithCommon.Constants.Roles.AdministradorGlobal))
            throw new ForbiddenAppException("MFA es obligatorio para el Administrador Global.");
        if (!user.TwoFactorEnabled)
            throw new ConflictException("MFA ya está desactivada.");
        if (!await _users.CheckPasswordAsync(user, dto.Password) ||
            !await _users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, dto.Codigo))
            throw new UnauthorizedAppException("Credenciales o segundo factor inválidos.");
        await CompleteChange(user, false);
        await transaction.CommitAsync();
        _transport.Clear(HttpContext, handle);
        return NoContent();
    }
}
