using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace OrqelithCommon.Realtime;

/// <summary>Closes revoked WebSockets even when no business event is being published.</summary>
internal sealed class TenantSessionRevocationMonitor : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
    private readonly TenantConnectionRegistry _registry;
    private readonly TenantSessionValidator _validator;
    private readonly ILogger<TenantSessionRevocationMonitor> _logger;

    public TenantSessionRevocationMonitor(TenantConnectionRegistry registry,
        TenantSessionValidator validator, ILogger<TenantSessionRevocationMonitor> logger)
    {
        _registry = registry;
        _validator = validator;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                // Bounded parallelism prevents one slow Auth response from blocking every socket.
                await Parallel.ForEachAsync(_registry.Snapshot(),
                    new ParallelOptions
                    {
                        MaxDegreeOfParallelism = 8,
                        CancellationToken = stoppingToken
                    },
                    async (connection, ct) =>
                    {
                        if (await _validator.IsActiveAsync(connection.AccessToken, ct))
                            return;
                        if (ct.IsCancellationRequested)
                            return;
                        _registry.Remove(connection.Id);
                        connection.Caller.Abort();
                        _logger.LogInformation(
                            "Conexión SignalR cerrada por sesión no válida. ConnectionId: {ConnectionId}",
                            connection.Id);
                    });
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Graceful shutdown.
        }
    }
}
