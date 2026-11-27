using System;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
namespace OrqelithAuth.Modules.Auth.Controllers;

public sealed record EmailVerifyDto(Guid UsuarioId, [param: Required] string Token);
public sealed record ResetRequestDto([param: Required, EmailAddress] string Email);
public sealed record ResetConfirmDto(Guid UsuarioId, [param: Required] string Token,
    [param: Required] string NuevaContrasena);
[ApiController]
[Route("api/auth/email")]
[EnableRateLimiting("auth-public")]
public sealed class EmailSecurityController : ControllerBase
{
    private readonly UserManager<Usuario> _users;
    private readonly AuthDbContext _db;
    private readonly ISecurityEmailDelivery _mail;
    private bool MailEnabled => HttpContext.RequestServices.GetRequiredService<IConfiguration>().GetValue("Mail:SecurityFlowsEnabled", false);
    private void RequireMail()
    {
        if (!MailEnabled)
            throw new ForbiddenAppException("El servicio de correo todavía no está disponible.");
    }
    public EmailSecurityController(UserManager<Usuario> users, AuthDbContext db, ISecurityEmailDelivery mail)
    {
        _users = users;
        _db = db;
        _mail = mail;
    }

    [Authorize]
    [HttpPost("enviar-confirmacion")]
    public async Task<IActionResult> SendConfirmation()
    {
        RequireMail();
        var user = await _users.FindByIdAsync(User.RequiredUserId().ToString())
            ?? throw new UnauthorizedAppException("Usuario no encontrado.");
        if (user.EmailConfirmed)
            return NoContent();
        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        await _mail.SendAsync(user.Email!, "Verifica tu cuenta Orqelith",
            "UsuarioId: " + user.Id + "\nToken de verificación: " + token +
            "\nIntroduce estos datos en POST api/auth/email/confirmar. No compartas el token. Vence en 24 horas.");
        return Accepted();
    }
    [AllowAnonymous]
    [HttpPost("confirmar")]
    public async Task<IActionResult> Confirm(EmailVerifyDto dto)
    {
        var user = await _users.FindByIdAsync(dto.UsuarioId.ToString());
        if (user is null)
            throw new UnauthorizedAppException("Código inválido.");
        var result = await _users.ConfirmEmailAsync(user, dto.Token);
        if (!result.Succeeded)
            throw new UnauthorizedAppException("Código inválido.");
        _db.EventosAuditoria.Add(new AuditEvent
        {
            ActorId = user.Id,
            Accion = "CORREO_CONFIRMADO"
        });
        await _db.SaveChangesAsync();
        return NoContent();
    }
    [AllowAnonymous]
    [HttpPost("recuperacion/solicitar")]
    public async Task<IActionResult> RequestReset(ResetRequestDto dto)
    {
        RequireMail();
        var user = await _users.FindByEmailAsync(dto.Email.Trim());
        if (user?.EmailConfirmed == true && user.Activo)
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            try
            {
                await _mail.SendAsync(user.Email!, "Recuperación de acceso Orqelith",
                    "UsuarioId: " + user.Id + "\nToken de recuperación: " + token +
                    "\nUsa POST api/auth/email/recuperacion/confirmar. No compartas el token. Vence en 30 minutos.");
            }
            catch (Exception)
            {
                // Misma respuesta que usuario inexistente: no revelar presencia de cuentas por fallo SMTP.
                HttpContext.RequestServices.GetRequiredService<ILogger<EmailSecurityController>>()
                    .LogWarning("Entrega de correo de recuperación no disponible.");
            }
        }
        // El solicitante no puede inferir si un correo existe.
        return Accepted();
    }
    [AllowAnonymous]
    [HttpPost("recuperacion/confirmar")]
    public async Task<IActionResult> Reset(ResetConfirmDto dto)
    {
        RequireMail();
        var user = await _users.FindByIdAsync(dto.UsuarioId.ToString());
        if (user is null || !user.Activo || !user.EmailConfirmed)
            throw new UnauthorizedAppException("Datos de recuperación inválidos.");
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var result = await _users.ResetPasswordAsync(user, dto.Token, dto.NuevaContrasena);
        if (!result.Succeeded)
            throw new UnauthorizedAppException("Datos de recuperación inválidos.");
        user.CambioContrasenaPendiente = false;
        if (!(await _users.UpdateAsync(user)).Succeeded)
            throw new ConflictException("La cuenta cambió.");
        await _db.RefreshTokens.Where(r => r.UsuarioId == user.Id && r.RevocadoUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevocadoUtc, (DateTimeOffset?)DateTimeOffset.UtcNow));
        _db.EventosAuditoria.Add(new AuditEvent
        {
            ActorId = user.Id,
            Accion = "CONTRASENA_RESTABLECIDA"
        });
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        return NoContent();
    }
}
