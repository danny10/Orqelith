using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Auth.Services;

/// <summary>Authenticated encryption with a separate purpose per account and token type.
/// Never log cleartext, ciphertext or key material.</summary>
public sealed class MfaSecretProtector(IDataProtectionProvider provider)
{
    public const string Prefix = "orq:mfa:v1:";
    public const string LoginProvider = "[AspNetUserStore]";
    public const string Authenticator = "AuthenticatorKey";
    public const string RecoveryCodes = "RecoveryCodes";
    public static bool IsSensitive(string loginProvider, string name) =>
        loginProvider == LoginProvider && (name == Authenticator || name == RecoveryCodes);
    private IDataProtector For(Guid user, string name) =>
        provider.CreateProtector("Orqelith.MfaSecrets.v1", user.ToString("D"), name);
    public string Protect(Guid user, string name, string value) => Prefix + For(user, name).Protect(value);
    public string Unprotect(Guid user, string name, string value)
    {
        if (!value.StartsWith(Prefix, StringComparison.Ordinal))
            throw new DependencyException("Protección MFA pendiente de actualización. Contacta al administrador.");
        try
        {
            return For(user, name).Unprotect(value[Prefix.Length..]);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            throw new DependencyException("No fue posible verificar la protección MFA. Contacta al administrador.");
        }
    }
    public static MfaSecretProtector Create(IConfiguration configuration, IHostEnvironment environment) =>
        new(CreateKeyRing(configuration, environment));

    public static IDataProtectionProvider CreateKeyRing(IConfiguration configuration, IHostEnvironment environment)
    {
        var path = configuration["Security:MfaKeyDirectory"];
        if (string.IsNullOrWhiteSpace(path))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException("Configure Security:MfaKeyDirectory fuera del repositorio.");
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(local))
                throw new InvalidOperationException("Configure Security:MfaKeyDirectory.");
            path = Path.Combine(local, "Orqelith", "MfaKeys");
        }
        if (!Path.IsPathFullyQualified(path))
            throw new InvalidOperationException("Security:MfaKeyDirectory requiere una ruta absoluta.");
        var directory = new DirectoryInfo(path);
        var content = Path.GetFullPath(environment.ContentRootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        var root = new DirectoryInfo(content);
        for (var parent = root; parent is not null; parent = parent.Parent)
            if (File.Exists(Path.Combine(parent.FullName, "Orqelith.sln")) || Directory.Exists(Path.Combine(parent.FullName, ".git")))
                root = parent;
        var source = root.FullName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (directory.FullName.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Equals(source, comparison) || directory.FullName.StartsWith(source + Path.DirectorySeparatorChar, comparison))
            throw new InvalidOperationException("El almacén MFA debe estar fuera del código fuente.");
        if (OperatingSystem.IsWindows())
            directory.Create();
        else
        {
            Directory.CreateDirectory(directory.FullName, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var mode = File.GetUnixFileMode(directory.FullName);
            if ((mode & (UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.GroupExecute |
                         UnixFileMode.OtherRead | UnixFileMode.OtherWrite | UnixFileMode.OtherExecute)) != 0)
                throw new InvalidOperationException("El directorio MFA requiere permisos 0700.");
        }
        return DataProtectionProvider.Create(directory, builder =>
        {
            builder.SetApplicationName("Orqelith.Auth.Mfa.v1");
            // Current Windows account protects keys at rest; preserve this account on restart.
            ApplyKeyProtection(builder, configuration, environment);
        });
    }

    public static void ApplyKeyProtection(IDataProtectionBuilder builder, IConfiguration configuration, IHostEnvironment environment)
    {
        var certificatePath = configuration["Security:DataProtectionCertificatePath"];
        if (string.IsNullOrWhiteSpace(certificatePath))
        {
            if (OperatingSystem.IsWindows())
                builder.ProtectKeysWithDpapi();
            else if (!environment.IsDevelopment())
                throw new InvalidOperationException("Configure un certificado de Data Protection en el entorno no Development.");
            return;
        }
        if (!Path.IsPathFullyQualified(certificatePath))
            throw new InvalidOperationException("El certificado de Data Protection requiere una ruta absoluta.");
        try
        {
            var certificate = X509CertificateLoader.LoadPkcs12FromFile(certificatePath,
                configuration["Security:DataProtectionCertificatePassword"], X509KeyStorageFlags.EphemeralKeySet);
            if (!certificate.HasPrivateKey)
            {
                certificate.Dispose();
                throw new InvalidOperationException("El certificado de Data Protection requiere clave privada.");
            }
            // The provider needs this certificate for its entire lifetime. Never log its material.
            builder.ProtectKeysWithCertificate(certificate);
        }
        catch (Exception ex) when (ex is CryptographicException or IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException("No fue posible cargar el certificado de Data Protection.");
        }
    }
}

// The two Auth secret purposes share one persistent provider, without changing Identity token keys.
public sealed record AuthSecretKeyRing(IDataProtectionProvider Provider);
