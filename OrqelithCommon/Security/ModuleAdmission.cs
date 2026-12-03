using System;
using System.Net;
using System.Collections.Generic;
using System.Net.Http;
using OrqelithCommon.Helpers;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Realtime;

namespace OrqelithCommon.Security;

// Stable identifiers shared with Auth. This is an additional admission check, not a permission grant.
public static class BusinessModules
{
    public const string Clientes = "clientes";
    public const string Cobros = "cobros";
    public const string Pagos = "pagos";
    public const string Flujos = "flujos-aprobacion";
}

public interface IModuleAdmission
{
    Task RequireNewOperationAsync(string code);
}

public sealed class RemoteModuleAdmission(IHttpContextAccessor accessor, IHttpClientFactory clients,
    IReadOnlySet<string> allowedCodes) : IModuleAdmission
{
    public async Task RequireNewOperationAsync(string code)
    {
        if (!allowedCodes.Contains(code))
            throw new InvalidOperationException("Módulo no configurable.");
        var http = accessor.HttpContext ?? throw new UnauthorizedAppException("Falta contexto autenticado.");
        var token = RealtimeTokenReader.Read(http.Request);
        if (string.IsNullOrWhiteSpace(token))
            throw new UnauthorizedAppException("Falta token Bearer.");
        using var request = BearerRequest.Create(HttpMethod.Get, $"api/modulos/admision/{code}", token);
        try
        {
            using var response = await clients.CreateClient("orqelith-auth-sessions").SendAsync(request,
                HttpCompletionOption.ResponseHeadersRead, http.RequestAborted);
            switch (response.StatusCode)
            {
                case HttpStatusCode.NoContent:
                    return;
                case HttpStatusCode.Conflict:
                    throw new ConflictException("Las nuevas altas de este módulo están pausadas para la organización.");
                case HttpStatusCode.Unauthorized:
                    throw new UnauthorizedAppException("La sesión ya no es válida.");
                case HttpStatusCode.Forbidden:
                    throw new ForbiddenAppException("No tienes permiso para esta operación.");
                default:
                    throw new DependencyException("No fue posible comprobar la disponibilidad del módulo.");
            }
        }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            throw new DependencyException("No fue posible comprobar la disponibilidad del módulo.");
        }
    }
}
