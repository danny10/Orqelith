using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using OrqelithCommon.Exceptions;

namespace OrqelithCommon.Middlewares;

public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException exception) when (context.RequestAborted.IsCancellationRequested &&
            exception.CancellationToken == context.RequestAborted)
        {
            // The client disconnected; do not write an error response to an aborted request.
            return;
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
                throw;
            int status = exception is AppException app ? app.StatusCode : StatusCodes.Status500InternalServerError;
            if (status >= 500)
                _logger.LogError("Fallo no controlado {TraceId} {ExceptionType}",
                    context.TraceIdentifier, exception.GetType().Name);
            else
                _logger.LogWarning("Solicitud rechazada {TraceId} {StatusCode} {ExceptionType}",
                context.TraceIdentifier, status, exception.GetType().Name);
            context.Response.Clear();
            context.Response.StatusCode = status;
            var problem = new ProblemDetails
            {
                Status = status,
                Title = status >= 500 ? "Error interno del servidor" : exception.Message,
                Detail = status >= 500 ? "Consulte el identificador de seguimiento." : exception.Message,
                Instance = context.Request.Path.ToString()
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;
            if (exception is UnauthorizedAppException { Code: { } code })
                problem.Extensions["code"] = code;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}
