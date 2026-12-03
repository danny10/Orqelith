using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace OrqelithCommon.Security;

public static class JwtConfigurationExtensions
{
    private static bool HasSessionMfa(ClaimsPrincipal user, TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        return user.HasClaim("amr", "mfa") &&
            long.TryParse(user.FindFirst("mfa_ts")?.Value, out var unix) &&
            unix <= now.ToUnixTimeSeconds() + 60 &&
            unix >= now.AddHours(-SessionPolicy.AbsoluteHours).ToUnixTimeSeconds();
    }

    public static IServiceCollection AddOrqelithJwt(this IServiceCollection services, IConfiguration configuration, bool isIssuer = false)
    {
        var options = configuration.GetSection("Jwt").Get<JwtOptions>()
            ?? throw new InvalidOperationException("Falta la configuración JWT.");
        JwtSigningConfiguration.Validate(options, isIssuer);
        services.AddSingleton(Options.Create(options));
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.MapInboundClaims = false;
            });
        // Un endpoint nuevo sin [Authorize] no queda público por accidente.
        // Las excepciones explícitas [AllowAnonymous] (register/login/refresh/health) se respetan.
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<TimeProvider>((jwt, clock) => jwt.TokenValidationParameters = JwtSigningConfiguration.ValidationParameters(options, clock));
        services.AddAuthorization();
        services.AddOptions<AuthorizationOptions>().Configure<TimeProvider>((policy, clock) =>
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
                          HasSessionMfa(context.User, clock))));
            // La MFA de la cuenta privilegiada se valida al emitir el JWT y al revisar sesión en Auth.
            policy.AddPolicy("admin-mfa", builder => builder.RequireAuthenticatedUser()
                .RequireAssertion(ctx => HasSessionMfa(ctx.User, clock)));
        });
        return services;
    }
}
