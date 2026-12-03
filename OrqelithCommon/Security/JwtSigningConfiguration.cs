using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace OrqelithCommon.Security;

/// <summary>Explicit, locally configured key ring. Never resolve key material from a token URL.</summary>
public static class JwtSigningConfiguration
{
    private static bool LegacyConfigured(JwtOptions options, TimeProvider clock) =>
        options.SigningAlgorithm == SecurityAlgorithms.HmacSha256 ||
        (options.AcceptLegacyUntilUtc is { } cutoff && clock.GetUtcNow() < cutoff);

    private static bool SecureSecret(string value) => !string.IsNullOrWhiteSpace(value) && Encoding.UTF8.GetByteCount(value) >= 32;

    public static void Validate(JwtOptions options, bool isIssuer) => Validate(options, isIssuer, TimeProvider.System);

    public static void Validate(JwtOptions options, bool isIssuer, TimeProvider? clock)
    {
        clock ??= TimeProvider.System;
        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience) || options.AccessTokenMinutes <= 0)
            throw new InvalidOperationException("Configuración de emisor, audiencia o vigencia JWT inválida.");
        if (options.SigningAlgorithm is not (SecurityAlgorithms.HmacSha256 or SecurityAlgorithms.RsaSha256))
            throw new InvalidOperationException("Algoritmo JWT no autorizado.");
        if (LegacyConfigured(options, clock) && !SecureSecret(options.Key))
            throw new InvalidOperationException("Jwt:Key heredada requiere al menos 32 bytes.");
        if (options.SigningAlgorithm == SecurityAlgorithms.HmacSha256 && options.RsaPublicKeys.Count > 0 && options.AcceptLegacyUntilUtc is null)
            throw new InvalidOperationException("La transición JWT exige una fecha límite HS256 explícita.");
        if (options.SigningAlgorithm == SecurityAlgorithms.RsaSha256 && options.RsaPublicKeys.Count == 0)
            throw new InvalidOperationException("RS256 requiere claves públicas configuradas.");
        _ = PublicKeys(options);
        if (!isIssuer)
        {
            if (!string.IsNullOrEmpty(options.RsaPrivateKey) || !string.IsNullOrEmpty(options.RefreshDeliveryKey))
                throw new InvalidOperationException("Las claves privadas y de renovación solo pertenecen a Auth.");
            return;
        }
        if (options.SigningAlgorithm == SecurityAlgorithms.HmacSha256 && options.AcceptLegacyUntilUtc is { } cutoff && cutoff <= clock.GetUtcNow())
            throw new InvalidOperationException("La fecha límite de firma HS256 ya pasó.");
        if (!string.IsNullOrEmpty(options.RefreshDeliveryKey) && !SecureSecret(options.RefreshDeliveryKey))
            throw new InvalidOperationException("Jwt:RefreshDeliveryKey requiere al menos 32 bytes.");
        if (options.SigningAlgorithm == SecurityAlgorithms.RsaSha256)
        {
            if (!SecureSecret(options.RefreshDeliveryKey) || string.Equals(options.RefreshDeliveryKey, options.Key, StringComparison.Ordinal))
                throw new InvalidOperationException("Configure un secreto de renovación exclusivo de Auth y distinto de Jwt:Key antes de migrar.");
            using var rsa = OpenPrivateKey(options);
            if (!options.RsaPublicKeys.TryGetValue(options.RsaSigningKeyId, out var publicValue) ||
                !rsa.ExportSubjectPublicKeyInfo().SequenceEqual(Convert.FromBase64String(publicValue)))
                throw new InvalidOperationException("La clave privada RSA no coincide con el kid público activo.");
        }
    }

    private static Dictionary<string, SecurityKey> PublicKeys(JwtOptions options)
    {
        var keys = new Dictionary<string, SecurityKey>(StringComparer.Ordinal);
        foreach (var entry in options.RsaPublicKeys)
        {
            if (string.IsNullOrWhiteSpace(entry.Key) || entry.Key.Length > 128)
                throw new InvalidOperationException("Identificador de clave JWT inválido.");
            try
            {
                var bytes = Convert.FromBase64String(entry.Value);
                using var rsa = RSA.Create();
                rsa.ImportSubjectPublicKeyInfo(bytes, out var read);
                if (read != bytes.Length || rsa.KeySize < 2048)
                    throw new CryptographicException();
                keys.Add(entry.Key, new RsaSecurityKey(rsa.ExportParameters(false)) { KeyId = entry.Key });
            }
            catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
            {
                throw new InvalidOperationException("Clave pública RSA inválida; se requiere SPKI DER y mínimo 2048 bits.");
            }
        }
        return keys;
    }

    public static RSA OpenPrivateKey(JwtOptions options)
    {
        var rsa = RSA.Create();
        byte[]? bytes = null;
        try
        {
            bytes = Convert.FromBase64String(options.RsaPrivateKey);
            rsa.ImportPkcs8PrivateKey(bytes, out var read);
            if (read != bytes.Length || rsa.KeySize < 2048)
                throw new CryptographicException();
            return rsa;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException or ArgumentException)
        {
            rsa.Dispose();
            throw new InvalidOperationException("Clave privada RSA inválida; se requiere PKCS#8 DER y mínimo 2048 bits.");
        }
        finally { if (bytes is not null) CryptographicOperations.ZeroMemory(bytes); }
    }

    public static TokenValidationParameters ValidationParameters(JwtOptions options) => ValidationParameters(options, TimeProvider.System);

    public static TokenValidationParameters ValidationParameters(JwtOptions options, TimeProvider? clock)
    {
        clock ??= TimeProvider.System;
        var publicKeys = PublicKeys(options);
        var legacy = LegacyConfigured(options, clock) ? new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key)) : null;
        var algorithms = new List<string>();
        if (legacy is not null)
            algorithms.Add(SecurityAlgorithms.HmacSha256);
        if (publicKeys.Count > 0)
            algorithms.Add(SecurityAlgorithms.RsaSha256);
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.Issuer,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidAlgorithms = algorithms,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role,
            TryAllIssuerSigningKeys = false,
            IssuerSigningKeyResolver = (_, _, kid, _) =>
            {
                // The legacy key has no kid. Never try every key for an unknown identifier.
                if (string.IsNullOrEmpty(kid))
                    return legacy is not null && (options.AcceptLegacyUntilUtc is not { } cutoff || clock.GetUtcNow() < cutoff)
                        ? new SecurityKey[] { legacy } : Array.Empty<SecurityKey>();
                return publicKeys.TryGetValue(kid, out var key) ? new[] { key } : Array.Empty<SecurityKey>();
            }
        };
        // Bind algorithm and key type explicitly during coexistence; do not infer trust from alg/kid.
        if (publicKeys.Count > 0)
            parameters.AlgorithmValidator = (algorithm, key, _, _) =>
                algorithm == SecurityAlgorithms.RsaSha256 && key is RsaSecurityKey ||
                algorithm == SecurityAlgorithms.HmacSha256 && key is SymmetricSecurityKey && legacy is not null &&
                (options.AcceptLegacyUntilUtc is not { } cutoff || clock.GetUtcNow() < cutoff);
        return parameters;
    }
}
