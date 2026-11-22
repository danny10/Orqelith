using System;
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
public sealed record MfaCodeDto([param: Required] string Codigo);
[ApiController]
[Route("api/auth/mfa")]
[Authorize]
[EnableRateLimiting("auth-public")]
public sealed class MfaController : ControllerBase
{
    private readonly UserManager<Usuario> _users;
    private readonly AuthDbContext _db;
    public MfaController(UserManager<Usuario> users, AuthDbContext db) { _users = users; _db = db; }

    [HttpPost("setup")]
    public async Task<IActionResult> Setup(MfaSetupDto dto)
    {
        var user = await _users.FindByIdAsync(User.RequiredUserId().ToString());
        if (user is null || !await _users.CheckPasswordAsync(user, dto.Password))
            throw new UnauthorizedAppException("Credenciales inválidas.");
        if (user.TwoFactorEnabled) throw new ConflictException("MFA ya está activa.");
        var key = await _users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
        {
            var result = await _users.ResetAuthenticatorKeyAsync(user);
            if (!result.Succeeded) throw new BusinessException("No se pudo generar el autenticador.");
            key = await _users.GetAuthenticatorKeyAsync(user);
        }
        // La clave solo se devuelve al titular autenticado por contraseña; nunca se registra en logs.
        return Ok(new { secret = key, algoritmo = "TOTP", intervaloSegundos = 30 });
    }
    [HttpPost("enable")]
    public async Task<IActionResult> Enable(MfaCodeDto dto)
    {
        var user = await _users.FindByIdAsync(User.RequiredUserId().ToString())
            ?? throw new UnauthorizedAppException("Usuario inválido.");
        if (!await _users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, dto.Codigo))
            throw new UnauthorizedAppException("Código inválido.");
        var result = await _users.SetTwoFactorEnabledAsync(user, true);
        if (!result.Succeeded) throw new BusinessException("No fue posible activar MFA.");
        _db.EventosAuditoria.Add(new AuditEvent { ActorId = user.Id, Accion = "MFA_ACTIVADA" });
        await _db.SaveChangesAsync();
        // Obligación de reautenticación: la sesión actual no lleva amr=mfa.
        return NoContent();
    }
}
