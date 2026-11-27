using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace OrqelithCobros.Operations;

public sealed class RemoteClientesReadinessCheck : IHealthCheck
{
    private readonly IHttpClientFactory _clients;
    public RemoteClientesReadinessCheck(IHttpClientFactory clients) => _clients = clients;
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _clients.CreateClient("orqelith-clientes-readiness")
                .GetAsync("health/ready", cancellationToken);
            return response.IsSuccessStatusCode ? HealthCheckResult.Healthy("Clientes listo")
                : HealthCheckResult.Unhealthy("Clientes no está listo");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("Clientes no disponible");
        }
    }
}
