using OrqelithAuth.Modules.Auth.Services;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class LoginFailureTimingTests
{
    [Theory]
    [InlineData(0, 500)]
    [InlineData(120, 380)]
    [InlineData(500, 0)]
    [InlineData(900, 0)]
    public void AppliesOneBoundedFloorWithoutAdditionalDelayForSlowRequests(int elapsed, int expected) =>
        Assert.Equal(TimeSpan.FromMilliseconds(expected), LoginFailureTiming.Remaining(TimeSpan.FromMilliseconds(elapsed)));

    [Fact]
    public void PreservesMfaAndAuthenticatedAccountStateResponses()
    {
        Assert.True(LoginFailureTiming.IsGenericRejection(new UnauthorizedAppException(LoginFailureTiming.GenericMessage)));
        Assert.False(LoginFailureTiming.IsGenericRejection(new UnauthorizedAppException("Código MFA requerido.", "MFA_REQUIRED")));
        Assert.False(LoginFailureTiming.IsGenericRejection(new UnauthorizedAppException("Cuenta desactivada.", "ACCOUNT_DISABLED")));
    }
}
