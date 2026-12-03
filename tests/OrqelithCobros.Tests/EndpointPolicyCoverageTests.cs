using Orqelith.Tests.Shared;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class EndpointPolicyCoverageTests
{
    [Fact]
    public void EveryDiscoveredMvcActionDeclaresAnAuthorizationDecision() =>
        EndpointPolicyAssertions.Verify(typeof(OrqelithCobros.Modules.Cobros.Controllers.CobrosController).Assembly);
}
