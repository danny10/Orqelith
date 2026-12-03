using System;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace OrqelithAuth.Modules.Auth.Services;

// Only the offline CLI uses this reader. Never log, serialize or echo credentials.
public sealed class BootstrapCredentials
{
    private BootstrapCredentials(string email, string password)
    {
        Email = email;
        Password = password;
    }

    public string Email
    {
        get;
    }
    public string Password
    {
        get;
    }

    public static BootstrapCredentials Read(TextReader reader)
    {
        byte[]? bytes = null;
        try
        {
            var line = reader.ReadLine();
            if (string.IsNullOrWhiteSpace(line))
                throw new FormatException();
            bytes = Convert.FromBase64String(line);
            using var document = JsonDocument.Parse(bytes);
            var email = document.RootElement.GetProperty("Email").GetString()?.Trim();
            var password = document.RootElement.GetProperty("Password").GetString();
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                throw new FormatException();
            return new BootstrapCredentials(email, password);
        }
        catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException or System.Collections.Generic.KeyNotFoundException)
        {
            throw new InvalidOperationException("Entrada privada de bootstrap inválida.");
        }
        finally
        {
            if (bytes is not null)
                CryptographicOperations.ZeroMemory(bytes);
        }
    }
}
