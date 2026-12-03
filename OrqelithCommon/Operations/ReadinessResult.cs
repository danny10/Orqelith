using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace OrqelithCommon.Operations;

public static class ReadinessResult
{
    public static HealthCheckResult FromHttpStatus(bool successful, string dependency) => successful
        ? HealthCheckResult.Healthy(dependency + " listo")
        : HealthCheckResult.Unhealthy(dependency + " no está listo");

    public static HealthCheckResult Unavailable(string dependency) =>
        HealthCheckResult.Unhealthy(dependency + " no disponible");
}
