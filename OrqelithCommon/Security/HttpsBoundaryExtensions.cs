using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
namespace OrqelithCommon.Security;

public static class HttpsBoundaryExtensions
{
    /// <summary>
    /// Production requires HTTPS. For TLS termination at a reverse proxy, set
    /// ReverseProxy:TrustedProxies to its explicit peer IP(s); forwarded proto is never trusted
    /// from arbitrary clients. Development on localhost remains HTTP-compatible.
    /// </summary>
    public static IApplicationBuilder UseOrqelithHttpsBoundary(this IApplicationBuilder app,
        IConfiguration config)
    {
        var environment = app.ApplicationServices.GetRequiredService<IHostEnvironment>();
        if (environment.IsDevelopment())
            return app;
        var configured = config.GetSection("ReverseProxy:TrustedProxies").Get<string[]>() ?? Array.Empty<string>();
        if (configured.Length > 0)
        {
            var headers = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedFor,
                ForwardLimit = 1,
                RequireHeaderSymmetry = true
            };
            foreach (var value in configured)
            {
                if (!IPAddress.TryParse(value, out var peer))
                    throw new InvalidOperationException("ReverseProxy:TrustedProxies solo admite IP explícitas.");
                headers.KnownProxies.Add(peer);
            }
            app.UseForwardedHeaders(headers);
        }
        return app.Use(async (ctx, next) =>
        {
            if (!ctx.Request.IsHttps)
            {
                ctx.Response.StatusCode = StatusCodes.Status426UpgradeRequired;
                return;
            }
            await next(ctx);
        });
    }
}
