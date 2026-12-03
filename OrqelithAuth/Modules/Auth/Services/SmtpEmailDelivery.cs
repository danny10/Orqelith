using System;
using System.Net;
using System.Net.Mail;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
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
    private readonly IOptionsMonitor<SecurityMailOptions> _options;
    private readonly IHostEnvironment _environment;

    public SmtpEmailDelivery(IOptionsMonitor<SecurityMailOptions> options, IHostEnvironment environment)
    {
        _options = options;
        _environment = environment;
    }

    public async Task SendAsync(string recipient, string subject, string body)
    {
        var (host, port, from, username, password, useSmtp) = ResolveDeliverySettings();

        // Mailpit captura mensajes localmente, sin TLS ni credenciales.
        // En SMTP real, EnableSsl exige STARTTLS; no se permite SMTP inseguro.
        MailAddress senderAddress;
        MailAddress recipientAddress;
        try
        {
            senderAddress = new MailAddress(from);
            recipientAddress = new MailAddress(recipient);
        }
        catch (FormatException)
        {
            throw new DependencyException("Configuración o destinatario de correo inválido.");
        }
        using var message = new MailMessage(senderAddress, recipientAddress)
        {
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        using var smtp = new SmtpClient(host, port)
        {
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            EnableSsl = useSmtp
        };
        if (useSmtp && !string.IsNullOrWhiteSpace(username))
            smtp.Credentials = new NetworkCredential(username, password);

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            await smtp.SendMailAsync(message, timeout.Token);
        }
        catch (Exception ex) when (ex is SmtpException || (ex is OperationCanceledException && timeout.IsCancellationRequested))
        {
            // Evitar filtrar información de infraestructura y tokens de seguridad.
            throw new DependencyException("No fue posible entregar el correo de seguridad.");
        }
    }

    private (string Host, int Port, string From, string? Username, string? Password, bool UseSmtp) ResolveDeliverySettings()
    {
        // Sin configuración explícita, Development usa Mailpit y Production usa SMTP seguro.
        SecurityMailOptions options;
        try
        {
            options = _options.CurrentValue;
        }
        catch (InvalidOperationException)
        {
            throw new DependencyException("Configuración de correo inválida.");
        }
        var mode = options.Mode;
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
            ? FirstConfigured(options.Mailpit.Host, "127.0.0.1")
            : FirstConfigured(options.Smtp.Host, options.SmtpHost);
        var from = useMailpit
            ? FirstConfigured(options.Mailpit.From, "no-reply@orqelith.test")
            : FirstConfigured(options.Smtp.From, options.From);
        var port = useMailpit
            ? options.Mailpit.Port ?? 1025
            : options.Smtp.Port ?? options.Port ?? 587;

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
            throw new DependencyException("El servidor SMTP o el remitente no están configurados.");
        if (port < 1 || port > 65535)
            throw new DependencyException("Puerto SMTP incorrecto.");

        var username = useMailpit ? null : FirstConfigured(options.Smtp.Username, options.Username);
        var password = useMailpit ? null : FirstConfigured(options.Smtp.Password, options.Password);
        if (useSmtp && (string.IsNullOrWhiteSpace(username) != string.IsNullOrWhiteSpace(password)))
            throw new DependencyException("Configure tanto el usuario como la contraseña SMTP.");

        return (host, port, from, username, password, useSmtp);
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

/// <summary>Bound to the existing Mail section; do not serialize or log this configuration.</summary>
public sealed class SecurityMailOptions
{
    public string? Mode
    {
        get; set;
    }
    public MailProfileOptions Mailpit { get; set; } = new();
    public MailProfileOptions Smtp { get; set; } = new();
    // Preserve the supported flat SMTP settings as fallback.
    public string? SmtpHost
    {
        get; set;
    }
    public string? From
    {
        get; set;
    }
    public int? Port
    {
        get; set;
    }
    public string? Username
    {
        get; set;
    }
    public string? Password
    {
        get; set;
    }
}

public sealed class MailProfileOptions
{
    public string? Host
    {
        get; set;
    }
    public string? From
    {
        get; set;
    }
    public int? Port
    {
        get; set;
    }
    public string? Username
    {
        get; set;
    }
    public string? Password
    {
        get; set;
    }
}
