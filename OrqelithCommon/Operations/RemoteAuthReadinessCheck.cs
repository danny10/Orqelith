using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace OrqelithCommon.Operations;

/// <summary>Remote Auth is required for access-token validation in Clientes and Cobros.</summary>
public sealed class RemoteAuthReadinessCheck : IHealthCheck
{
    private readonly IHttpClientFactory _clients;
    public RemoteAuthReadinessCheck(IHttpClientFactory clients) => _clients = clients;
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _clients.CreateClient("orqelith-auth-sessions")
                .GetAsync("health/ready", cancellationToken);
            return response.IsSuccessStatusCode
                ? HealthCheckResult.Healthy("Auth listo")
                : HealthCheckResult.Unhealthy("Auth no está listo");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("Auth no disponible");
        }
    }
}
