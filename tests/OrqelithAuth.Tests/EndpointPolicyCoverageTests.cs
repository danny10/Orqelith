using Orqelith.Tests.Shared;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class EndpointPolicyCoverageTests
{
    [Fact]
    public void EveryDiscoveredMvcActionDeclaresAnAuthorizationDecision() =>
        EndpointPolicyAssertions.Verify(typeof(OrqelithAuth.Modules.Auth.Controllers.AuthController).Assembly);
}
