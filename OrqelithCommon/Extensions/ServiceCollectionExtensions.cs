using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Middlewares;

namespace OrqelithCommon.Extensions;

public static class ServiceCollectionExtensions
{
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

    public static IApplicationBuilder UseOrqelithErrors(this IApplicationBuilder app) =>
        app.UseMiddleware<ExceptionHandlingMiddleware>();
}
