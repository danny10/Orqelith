using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OrqelithCommon.Operations;

/// <summary>Shared health result; the service itself owns the database connectivity operation.</summary>
public sealed class SqlReadinessCheck(Func<CancellationToken, Task<bool>> canConnect) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return await canConnect(cancellationToken)
                ? HealthCheckResult.Healthy("SQL Server disponible")
                : HealthCheckResult.Unhealthy("SQL Server no disponible");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("SQL Server no disponible");
        }
    }
}

public static class SqlReadinessExtensions
{
    public static IHealthChecksBuilder AddOrqelithSqlReadiness(this IHealthChecksBuilder builder,
        Func<IServiceProvider, CancellationToken, Task<bool>> canConnect) =>
        builder.Add(new HealthCheckRegistration("sql_server",
            services => new SqlReadinessCheck(ct => canConnect(services, ct)), null, null));
}
