using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
namespace OrqelithCommon.Operations;

/// <summary>Readiness checks database connectivity, unlike the lightweight liveness /health.</summary>
public sealed class SqlReadinessCheck<TContext> : IHealthCheck where TContext : DbContext
{
    private readonly TContext _db;
    public SqlReadinessCheck(TContext db) => _db = db;
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await _db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("SQL Server disponible")
                : HealthCheckResult.Unhealthy("SQL Server no disponible");
        }
        catch (System.Exception ex) when (ex is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("SQL Server no disponible");
        }
    }
}
