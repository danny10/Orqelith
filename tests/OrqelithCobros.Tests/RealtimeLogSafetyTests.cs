using OrqelithCommon.Realtime;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class RealtimeLogSafetyTests
{
    [Theory]
    [InlineData("/hubs/tenant?access_token=synthetic")]
    [InlineData("/hubs/tenant?ACCESS%5Ftoken=synthetic")]
    [InlineData("/hubs/tenant?access%255Ftoken=synthetic")]
    [InlineData("Authorization: Bearer synthetic")]
    [InlineData("accessToken")]
    public void RejectsCredentialBearingLogEntries(string text) => Assert.True(RealtimeLogSafety.ContainsCredentialMarker(text));

    [Theory]
    [InlineData("GET /hubs/tenant 101")]
    [InlineData("GET /api/cobros 200")]
    [InlineData("TraceId abc123")]
    public void RetainsNormalRequestDiagnostics(string text) => Assert.False(RealtimeLogSafety.ContainsCredentialMarker(text));
}
