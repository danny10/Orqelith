using System;
using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace OrqelithCommon.Security;

public static class ApiRateLimitExtensions
{
    public static string ClientPartitionKey(HttpContext http)
    {
        var ip = http.Connection.RemoteIpAddress;
        if (ip?.IsIPv4MappedToIPv6 == true)
            ip = ip.MapToIPv4();
        return ip?.ToString() ?? "unknown";
    }

    // Runs before JWT validation, limiting load on both this API and remote Auth.
    // A trusted reverse proxy must be configured before this middleware.
    public static IServiceCollection AddOrqelithApiRateLimit(this IServiceCollection services,
        IConfiguration configuration, int defaultPermitLimit = 300)
    {
        var enabled = configuration.GetValue("RateLimit:GeneralEnabled", true);
        var limit = configuration.GetValue("RateLimit:GeneralPermitLimit", defaultPermitLimit);
        var seconds = configuration.GetValue("RateLimit:GeneralWindowSeconds", 60);
        if (limit is < 1 or > 100000 || seconds is < 1 or > 3600)
            throw new InvalidOperationException("RateLimit general: configuración fuera de rango.");
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            if (enabled)
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            {
                return RateLimitPartition.GetFixedWindowLimiter(ClientPartitionKey(http), _ => new()
                {
                    PermitLimit = limit,
                    Window = TimeSpan.FromSeconds(seconds),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });
            options.OnRejected = async (context, cancellationToken) =>
            {
                var response = context.HttpContext.Response;
                response.StatusCode = StatusCodes.Status429TooManyRequests;
                response.Headers.CacheControl = "no-store";
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                    response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(retry.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                await Results.Problem(statusCode: 429, title: "Demasiadas solicitudes",
                    detail: "Demasiadas solicitudes. Intenta más tarde.",
                    extensions: new System.Collections.Generic.Dictionary<string, object?>
                    {
                        ["traceId"] = context.HttpContext.TraceIdentifier
                    }).ExecuteAsync(context.HttpContext);
            };
        });
        return services;
    }
}
