using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Realtime;

namespace OrqelithCommon.Security;

// For future branch-owned resources. This checks an operator/consulta assignment only.
// The caller MUST separately enforce the operation's permission and resource tenant/branch ownership.
public interface IBranchAssignmentScope
{
    Task RequireAssignmentAsync(Guid branchId);
}

public sealed class RemoteBranchAssignmentScope(IHttpContextAccessor accessor, IHttpClientFactory clients) : IBranchAssignmentScope
{
    public async Task RequireAssignmentAsync(Guid branchId)
    {
        var http = accessor.HttpContext ?? throw new UnauthorizedAppException("Falta contexto autenticado.");
        if (http.User.Identity?.IsAuthenticated != true)
            throw new UnauthorizedAppException("Falta autenticación.");
        if (branchId == Guid.Empty || !Guid.TryParse(http.User.FindFirst("org_id")?.Value, out var org) || org == Guid.Empty ||
            !Guid.TryParse(http.User.FindFirst("ctx")?.Value, out var ctx) || ctx == Guid.Empty ||
            !(http.User.IsInRole(global::OrqelithCommon.Constants.Roles.Operador) || http.User.IsInRole(global::OrqelithCommon.Constants.Roles.Consulta)))
            throw new ForbiddenAppException("Falta un ámbito de sucursal autorizado.");
        var token = RealtimeTokenReader.Read(http.Request);
        if (string.IsNullOrWhiteSpace(token))
            throw new UnauthorizedAppException("Falta token Bearer.");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"api/estructura/sucursales/{branchId:D}/asignaciones/propia");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using var response = await clients.CreateClient("orqelith-auth-sessions").SendAsync(request,
                HttpCompletionOption.ResponseHeadersRead, http.RequestAborted);
            switch (response.StatusCode)
            {
                case HttpStatusCode.NoContent:
                    return;
                case HttpStatusCode.Unauthorized:
                    throw new UnauthorizedAppException("La sesión ya no es válida.");
                case HttpStatusCode.Forbidden:
                    throw new ForbiddenAppException("No tienes asignación vigente a esta sucursal.");
                default:
                    throw new DependencyException("No fue posible comprobar el ámbito de sucursal.");
            }
        }
        catch (OperationCanceledException) when (http.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            throw new DependencyException("No fue posible comprobar el ámbito de sucursal.");
        }
    }
}
