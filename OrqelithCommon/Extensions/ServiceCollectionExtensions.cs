using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Middlewares;

namespace OrqelithCommon.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOrqelithAngularCors(this IServiceCollection services,
        IConfiguration configuration, IHostEnvironment environment) =>
        services.AddCors(options => options.AddPolicy("orqelith-angular", policy =>
        {
            var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                ?? (environment.IsDevelopment() ? new[] { "http://localhost:4200" } : Array.Empty<string>());
            if (origins.Length > 0)
                policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        }));

    // Solo expone un identificador generado por el servidor; no registra cabeceras ni cuerpos.
    public static IApplicationBuilder UseOrqelithTrace(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers["X-Trace-Id"] = context.TraceIdentifier;
                return System.Threading.Tasks.Task.CompletedTask;
            });
            await next(context);
        });

    public static IApplicationBuilder UseOrqelithProtectedApi(this IApplicationBuilder app,
        bool useAngularCors, Action<IApplicationBuilder>? afterAuthentication = null)
    {
        app.UseOrqelithErrors();
        app.UseRouting();
        if (useAngularCors)
            app.UseCors("orqelith-angular");
        app.UseRateLimiter();
        app.UseAuthentication();
        afterAuthentication?.Invoke(app);
        return app.UseAuthorization();
    }

    public static IApplicationBuilder UseOrqelithErrors(this IApplicationBuilder app) =>
        app.UseMiddleware<ExceptionHandlingMiddleware>();
}
