using System;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace OrqelithCommon.Security;

public static class JwtConfigurationExtensions
{
    private static bool HasSessionMfa(System.Security.Claims.ClaimsPrincipal user) =>
        user.HasClaim("amr", "mfa") &&
        long.TryParse(user.FindFirst("mfa_ts")?.Value, out var unix) &&
        unix <= DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 60 &&
        unix >= DateTimeOffset.UtcNow.AddHours(-8).ToUnixTimeSeconds();

    public static IServiceCollection AddOrqelithJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("Jwt").Get<JwtOptions>()
            ?? throw new InvalidOperationException("Falta la configuración JWT.");
        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience) ||
            Encoding.UTF8.GetByteCount(options.Key) < 32)
            throw new InvalidOperationException("Jwt:Issuer, Jwt:Audience y Jwt:Key (mínimo 32 bytes) son obligatorios.");
        services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Audience,
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = ClaimTypes.NameIdentifier,
                    RoleClaimType = ClaimTypes.Role
                };
            });
        // Un endpoint nuevo sin [Authorize] no queda público por accidente.
        // Las excepciones explícitas [AllowAnonymous] (register/login/refresh/health) se respetan.
        services.AddAuthorization(policy =>
        {
            policy.FallbackPolicy = new AuthorizationPolicyBuilder(JwtBearerDefaults.AuthenticationScheme)
                .RequireAuthenticatedUser().Build();
            foreach (var permission in Permissions.PolicyNames)
                policy.AddPolicy(permission, builder => builder.RequireAuthenticatedUser()
                    .RequireAssertion(context => !PasswordChangeRestriction.IsRequired(context.User) && context.User.HasPolicyGrant(permission) &&
                        (permission != Permissions.AuditoriaRead || context.User.IsInRole(OrqelithCommon.Constants.Roles.AdministradorGlobal)) &&
                        (!(permission.StartsWith("clientes.", StringComparison.Ordinal) || permission.StartsWith("cobros.", StringComparison.Ordinal) || permission.StartsWith("pagos.", StringComparison.Ordinal) || permission.StartsWith("flujos.", StringComparison.Ordinal)) ||
                         (Guid.TryParse(context.User.FindFirst("org_id")?.Value, out var tenantId) && tenantId != Guid.Empty)) &&
                        (!context.User.IsInRole(OrqelithCommon.Constants.Roles.AdministradorGlobal) ||
                          HasSessionMfa(context.User))));
            // La MFA de la cuenta privilegiada se valida al emitir el JWT y al revisar sesión en Auth.
            policy.AddPolicy("admin-mfa", builder => builder.RequireAuthenticatedUser()
                .RequireAssertion(ctx => HasSessionMfa(ctx.User)));
        });
        return services;
    }
}
