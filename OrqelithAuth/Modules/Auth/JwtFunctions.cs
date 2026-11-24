using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Auth.Services;

public sealed class JwtFunctions
{
    private readonly JwtOptions _config;
    public JwtFunctions(IOptions<JwtOptions> config) => _config = config.Value;

    public (string Token, DateTimeOffset ExpiresAtUtc) CreateAccessToken(Usuario user, IEnumerable<string> roles, Guid sesionId,
        Guid? organizacionId = null, IEnumerable<string>? permissions = null, DateTimeOffset? mfaUtc = null,
        DateTimeOffset? sessionEndsUtc = null)
    {
        // Nunca emitir JWT con mas de 15 minutos, incluso si un entorno tiene una configuracion antigua.
        var expires = DateTimeOffset.UtcNow.AddMinutes(Math.Min(_config.AccessTokenMinutes, 15));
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
        foreach (var role in roles) claims.Add(new Claim(ClaimTypes.Role, role));
        if (organizacionId.HasValue) claims.Add(new Claim("org_id", organizacionId.Value.ToString("D")));
        if (permissions is not null)
            foreach (var perm in permissions) claims.Add(new Claim(Permissions.ClaimType, perm));
        if (mfaUtc.HasValue)
        {
            claims.Add(new Claim("amr", "mfa"));
            claims.Add(new Claim("mfa_ts", mfaUtc.Value.ToUnixTimeSeconds().ToString()));
        }
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config.Key)), SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(_config.Issuer, _config.Audience, claims,
            expires: expires.UtcDateTime, signingCredentials: credentials);
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }

    public static string NewRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
