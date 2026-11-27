using System;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Auth.Services;

public interface ISecurityEmailDelivery
{
    Task SendAsync(string recipient, string subject, string body);
}

/// <summary>
/// Correo transaccional de seguridad. Mailpit es exclusivo de Development;
/// Smtp utiliza STARTTLS y admite credenciales de un proveedor real.
/// Los controladores no necesitan conocer el proveedor seleccionado.
/// </summary>
public sealed class SmtpEmailDelivery : ISecurityEmailDelivery
{
    private readonly IConfiguration _config;
    private readonly IHostEnvironment _environment;

    public SmtpEmailDelivery(IConfiguration config, IHostEnvironment environment)
    {
        _config = config;
        _environment = environment;
    }

    public async Task SendAsync(string recipient, string subject, string body)
    {
        // Sin configuración explícita, Development usa Mailpit y Production usa SMTP seguro.
        var mode = _config["Mail:Mode"];
        if (string.IsNullOrWhiteSpace(mode))
            mode = _environment.IsDevelopment() ? "Mailpit" : "Smtp";

        var useMailpit = string.Equals(mode, "Mailpit", StringComparison.OrdinalIgnoreCase);
        var useSmtp = string.Equals(mode, "Smtp", StringComparison.OrdinalIgnoreCase);
        if (!useMailpit && !useSmtp)
            throw new DependencyException("Modo de correo no reconocido. Use Mailpit o Smtp.");

        if (useMailpit && !_environment.IsDevelopment())
            throw new DependencyException("Mailpit solo está permitido en el entorno Development.");

        // El perfil SMTP guarda sus parámetros por separado del perfil Mailpit.
        // Los nombres antiguos Mail:SmtpHost, Mail:From, etc. se mantienen como fallback.
        var host = useMailpit
            ? FirstConfigured(_config["Mail:Mailpit:Host"], "127.0.0.1")
            : FirstConfigured(_config["Mail:Smtp:Host"], _config["Mail:SmtpHost"]);
        var from = useMailpit
            ? FirstConfigured(_config["Mail:Mailpit:From"], "no-reply@orqelith.test")
            : FirstConfigured(_config["Mail:Smtp:From"], _config["Mail:From"]);
        var port = useMailpit
            ? _config.GetValue<int?>("Mail:Mailpit:Port") ?? 1025
            : _config.GetValue<int?>("Mail:Smtp:Port") ?? _config.GetValue<int?>("Mail:Port") ?? 587;

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            throw new DependencyException("El servidor SMTP o el remitente no están configurados.");
        if (port < 1 || port > 65535)
            throw new DependencyException("Puerto SMTP incorrecto.");

        var username = useMailpit ? null : FirstConfigured(_config["Mail:Smtp:Username"], _config["Mail:Username"]);
        var password = useMailpit ? null : FirstConfigured(_config["Mail:Smtp:Password"], _config["Mail:Password"]);
        if (useSmtp && (string.IsNullOrWhiteSpace(username) != string.IsNullOrWhiteSpace(password)))
            throw new DependencyException("Configure tanto el usuario como la contraseña SMTP.");

        // Mailpit captura mensajes localmente, sin TLS ni credenciales.
        // En SMTP real, EnableSsl exige STARTTLS; no se permite SMTP inseguro.
        using var message = new MailMessage(new MailAddress(from), new MailAddress(recipient))
        {
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        using var smtp = new SmtpClient(host, port)
        {
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            EnableSsl = useSmtp,
            Timeout = 10000
        };
        if (useSmtp && !string.IsNullOrWhiteSpace(username))
            smtp.Credentials = new NetworkCredential(username, password);

        try
        {
            await smtp.SendMailAsync(message);
        }
        catch (SmtpException)
        {
            // Evitar filtrar información de infraestructura y tokens de seguridad.
            throw new DependencyException("No fue posible entregar el correo de seguridad.");
        }
    }

    private static string? FirstConfigured(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
                return value;
        }
        return null;
    }
}
