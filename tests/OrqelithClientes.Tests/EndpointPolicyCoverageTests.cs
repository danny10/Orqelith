using Orqelith.Tests.Shared;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class EndpointPolicyCoverageTests
{
    [Fact]
    public void EveryDiscoveredMvcActionDeclaresAnAuthorizationDecision() =>
        EndpointPolicyAssertions.Verify(typeof(OrqelithClientes.Modules.Empresas.Controllers.EmpresasController).Assembly);
}
