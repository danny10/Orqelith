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
        app.Use(async (ctx, next) =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/hubs"))
            {
                ctx.Response.OnStarting(() =>
                {
                    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
                    ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
                    ctx.Response.Headers["X-Frame-Options"] = "DENY";
                    // JSON APIs and the dedicated hub never serve an executable document. Swagger is excluded.
                    ctx.Response.Headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
                    ctx.Response.Headers.CacheControl = "no-store";
                    return Task.CompletedTask;
                });
            }
            await next(ctx);
        });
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
        app.UseHsts();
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
