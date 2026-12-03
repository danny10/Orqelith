using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.EmailSecurity.Repository;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.EmailSecurity.Services;

public sealed class EmailSecurityService(UserManager<Usuario> users, EmailSecurityRepository repository,
    ISecurityEmailDelivery mail, IConfiguration configuration,
    IPasswordRecoveryQueue recoveryQueue, TimeProvider? clock = null) : IEmailSecurityService
{
    private void RequireMail()
    {
        if (!configuration.GetValue("Mail:SecurityFlowsEnabled", false))
            throw new ForbiddenAppException("El servicio de correo todavía no está disponible.");
    }

    public async Task<bool> SendConfirmationAsync(Guid userId)
    {
        RequireMail();
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new UnauthorizedAppException("Usuario no encontrado.");
        if (user.EmailConfirmed)
            return false;
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        await mail.SendAsync(user.Email!, "Verifica tu cuenta Orqelith",
            "UsuarioId: " + user.Id + "\nToken de verificación: " + token +
            "\nIntroduce estos datos en POST api/auth/email/confirmar. No compartas el token. Vence en 24 horas.");
        return true;
    }

    public async Task ConfirmAsync(EmailVerifyDto dto)
    {
        var user = await users.FindByIdAsync(dto.UsuarioId.ToString());
        if (user is null)
            throw new UnauthorizedAppException("Código inválido.");
        var result = await users.ConfirmEmailAsync(user, dto.Token);
        if (!result.Succeeded)
            throw new UnauthorizedAppException("Código inválido.");
        await repository.SaveAuditAsync(new AuditEvent { CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(), ActorId = user.Id, Accion = "CORREO_CONFIRMADO" });
    }

    public Task RequestResetAsync(ResetRequestDto dto)
    {
        RequireMail();
        // Enqueue before reading Identity or contacting SMTP, irrespective of account existence.
        return recoveryQueue.EnqueueAsync(dto.Email.Trim());
    }

    internal async Task DeliverResetAsync(string email)
    {
        RequireMail();
        var user = await users.FindByEmailAsync(email);
        if (user?.EmailConfirmed == true && user.Activo)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            // Let the durable worker retry failures; the HTTP request never waits for SMTP.
            await mail.SendAsync(user.Email!, "Recuperación de acceso Orqelith",
                "UsuarioId: " + user.Id + "\nToken de recuperación: " + token +
                "\nUsa POST api/auth/email/recuperacion/confirmar. No compartas el token. Vence en 30 minutos.");
        }
    }

    public async Task ResetAsync(ResetConfirmDto dto)
    {
        RequireMail();
        var user = await users.FindByIdAsync(dto.UsuarioId.ToString());
        if (user is null || !user.Activo || !user.EmailConfirmed)
            throw new UnauthorizedAppException("Datos de recuperación inválidos.");
        await using var transaction = await repository.BeginResetAsync();
        var result = await users.ResetPasswordAsync(user, dto.Token, dto.NuevaContrasena);
        if (!result.Succeeded)
            throw new UnauthorizedAppException("Datos de recuperación inválidos.");
        user.CambioContrasenaPendiente = false;
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new ConflictException("La cuenta cambió.");
        await repository.RevokeSessionsAsync(user.Id);
        await repository.SaveAuditAsync(new AuditEvent { CreadaUtc = (clock ?? TimeProvider.System).GetUtcNow(), ActorId = user.Id, Accion = "CONTRASENA_RESTABLECIDA" });
        await transaction.CommitAsync();
    }
}
