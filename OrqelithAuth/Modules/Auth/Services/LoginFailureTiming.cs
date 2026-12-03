using System;
using System.Threading.Tasks;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.Auth.Services;

/// <summary>Bounded local mitigation for fast negative credential paths; not a constant-time guarantee.</summary>
public static class LoginFailureTiming
{
    public const string GenericMessage = "Credenciales inválidas.";
    public static TimeSpan MinimumDuration { get; } = TimeSpan.FromMilliseconds(500);

    public static bool IsGenericRejection(UnauthorizedAppException exception) =>
        exception.Code is null && string.Equals(exception.Message, GenericMessage, StringComparison.Ordinal);

    public static TimeSpan Remaining(TimeSpan elapsed) => elapsed >= MinimumDuration ? TimeSpan.Zero : MinimumDuration - elapsed;

    public static Task PadAsync(TimeProvider clock, long started)
    {
        var remaining = Remaining(clock.GetElapsedTime(started));
        return remaining > TimeSpan.Zero ? Task.Delay(remaining, clock) : Task.CompletedTask;
    }
}
