using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Auth.Services;

public sealed class JwtFunctions
{
    private readonly JwtOptions _config;
    private readonly TimeProvider _clock;
    public JwtFunctions(IOptions<JwtOptions> config, TimeProvider? clock = null)
    {
        _config = config.Value;
        _clock = clock ?? TimeProvider.System;
    }

    public (string Token, DateTimeOffset ExpiresAtUtc) CreateAccessToken(Usuario user, IEnumerable<string> roles, Guid sesionId,
        Guid? organizacionId = null, IEnumerable<string>? permissions = null, DateTimeOffset? mfaUtc = null,
        DateTimeOffset? sessionEndsUtc = null, Guid? contextId = null)
    {
        // Nunca emitir JWT con mas de 15 minutos, incluso si un entorno tiene una configuracion antigua.
        var expires = _clock.GetUtcNow().AddMinutes(Math.Min(_config.AccessTokenMinutes, SessionPolicy.AccessTokenMaxMinutes));
        if (sessionEndsUtc.HasValue && expires > sessionEndsUtc.Value)
            expires = sessionEndsUtc.Value;
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("sid", sesionId.ToString("D")),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email ?? string.Empty)
        };
        if (user.CambioContrasenaPendiente)
        {
            claims.Add(new Claim(PasswordChangeRestriction.Claim, "true"));
            // Defense in depth: callers cannot issue business claims for a restricted account.
            roles = Array.Empty<string>();
            permissions = Array.Empty<string>();
            organizacionId = null;
        }
        // Personal admission never confers organization authority, even if a caller supplies it accidentally.
        if (user.CuentaPersonal)
        {
            roles = Array.Empty<string>();
            permissions = Array.Empty<string>();
            organizacionId = null;
        }
        foreach (var role in roles)
            claims.Add(new Claim(ClaimTypes.Role, role));
        if (contextId.HasValue)
            claims.Add(new Claim("ctx", contextId.Value.ToString("D")));
        if (organizacionId.HasValue)
            claims.Add(new Claim("org_id", organizacionId.Value.ToString("D")));
        if (permissions is not null)
            foreach (var perm in permissions)
                claims.Add(new Claim(Permissions.ClaimType, perm));
        if (mfaUtc.HasValue)
        {
            claims.Add(new Claim("amr", "mfa"));
            claims.Add(new Claim("mfa_ts", mfaUtc.Value.ToUnixTimeSeconds().ToString()));
        }
        // Dispose private RSA handles after signing; do not cache providers backed by them.
        if (_config.SigningAlgorithm == SecurityAlgorithms.RsaSha256)
        {
            using var rsa = JwtSigningConfiguration.OpenPrivateKey(_config);
            var key = new RsaSecurityKey(rsa) { KeyId = _config.RsaSigningKeyId };
            key.CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false };
            return Write(new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
        }
        if (_config.SigningAlgorithm != SecurityAlgorithms.HmacSha256 ||
            (_config.AcceptLegacyUntilUtc is { } cutoff && _clock.GetUtcNow() >= cutoff))
            throw new InvalidOperationException("La firma JWT heredada no está habilitada.");
        return Write(new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config.Key)),
            SecurityAlgorithms.HmacSha256));

        (string, DateTimeOffset) Write(SigningCredentials credentials)
        {
            var jwt = new JwtSecurityToken(_config.Issuer, _config.Audience, claims,
                expires: expires.UtcDateTime, signingCredentials: credentials);
            return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
        }
    }

    // Domain separation: refresh delivery uses a dedicated Auth-only secret after migration.
    // Only the exact original credential + browser proof + attempt can reproduce its successor.
    public string DeriveBrowserRefresh(string originalHash, BrowserRefreshAttempt attempt) =>
        DeriveRefresh(string.IsNullOrEmpty(_config.RefreshDeliveryKey) ? _config.Key : _config.RefreshDeliveryKey, originalHash, attempt);

    // Only for replay of a successor already committed under the previous secret.
    // AuthService additionally enforces the existing 15-second delivery window and all session invariants.
    public string? DeriveLegacyBrowserRefresh(string originalHash, BrowserRefreshAttempt attempt) =>
        _config.AcceptLegacyUntilUtc is { } cutoff && _clock.GetUtcNow() < cutoff &&
        !string.IsNullOrEmpty(_config.Key) && !string.IsNullOrEmpty(_config.RefreshDeliveryKey) &&
        !string.Equals(_config.Key, _config.RefreshDeliveryKey, StringComparison.Ordinal)
            ? DeriveRefresh(_config.Key, originalHash, attempt) : null;

    private static string DeriveRefresh(string deliverySecret, string originalHash, BrowserRefreshAttempt attempt)
    {
        var key = HMACSHA256.HashData(Encoding.UTF8.GetBytes(deliverySecret),
            Encoding.UTF8.GetBytes("Orqelith.RefreshDelivery.v1"));
        try
        {
            var input = Encoding.UTF8.GetBytes($"{originalHash}\n{attempt.Handle}\n{attempt.Nonce}\n{attempt.Proof}");
            return Convert.ToBase64String(HMACSHA512.HashData(key, input));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public static string NewRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
