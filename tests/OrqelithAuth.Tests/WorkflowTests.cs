using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrqelithAuth.Modules.Flujos.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class WorkflowTests
{
    [Theory]
    [InlineData(Roles.Operador, Permissions.FlujosSolicitar, false)]
    [InlineData(Roles.Operador, Permissions.FlujosResolver, true)]
    [InlineData(Roles.Operador, "flujos.resolver.extra", false)]
    [InlineData(Roles.Consulta, Permissions.FlujosResolver, false)]
    [InlineData(Roles.AdministradorEmpresa, "", true)]
    public void ReviewerRequiresLiveRoleAndExactPermission(string role, string permission, bool expected) => Assert.Equal(expected, FlujoRules.PuedeResolver(role, permission));

    [Fact]
    public void OnlyAssignedNonRequesterCanDecide()
    {
        var requester = Guid.NewGuid();
        var reviewer = Guid.NewGuid();
        FlujoRules.VerificarDecision("pendiente", requester, reviewer, reviewer);
        Assert.Throws<ForbiddenAppException>(() => FlujoRules.VerificarDecision("pendiente", requester, reviewer, requester));
        Assert.Throws<ForbiddenAppException>(() => FlujoRules.VerificarDecision("pendiente", requester, reviewer, Guid.NewGuid()));
        Assert.Throws<ConflictException>(() => FlujoRules.VerificarDecision("aprobada", requester, reviewer, reviewer));
    }

    [Fact]
    public void TwoStageReviewersMustBeDistinctFromRequesterAndEachOther()
    {
        var requester = Guid.NewGuid();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        FlujoRules.VerificarResponsables(first, null, requester);
        FlujoRules.VerificarResponsables(first, second, requester);
        Assert.Throws<ConflictException>(() => FlujoRules.VerificarResponsables(first, first));
        Assert.Throws<ConflictException>(() => FlujoRules.VerificarResponsables(first, requester, requester));
        Assert.Throws<ConflictException>(() => FlujoRules.VerificarResponsables(requester, second, requester));
        Assert.Throws<ConflictException>(() => FlujoRules.VerificarResponsables(first, Guid.Empty));
        Assert.Throws<ConflictException>(() => FlujoRules.VerificarResponsables(Guid.Empty, null));
    }

    [Theory]
    [InlineData(Roles.Operador, Permissions.FlujosSolicitar, Permissions.FlujosResolver, true, false, false, false)]
    [InlineData(Roles.Operador, Permissions.FlujosResolver, Permissions.FlujosAccess, true, false, false, true)]
    [InlineData(Roles.Operador, Permissions.FlujosAccess, Permissions.FlujosAccess, true, false, false, false)]
    [InlineData(Roles.Operador, Permissions.FlujosResolver, Permissions.FlujosAccess, false, false, false, false)]
    [InlineData(Roles.Operador, Permissions.FlujosResolver, Permissions.FlujosAccess, true, true, false, false)]
    [InlineData(Roles.AdministradorEmpresa, Permissions.UsuariosManage, Permissions.FlujosResolver, true, false, false, true)]
    [InlineData(Roles.AdministradorGlobal, Permissions.UsuariosManage, Permissions.FlujosResolver, true, false, false, false)]
    [InlineData(Roles.AdministradorGlobal, Permissions.UsuariosManage, Permissions.FlujosResolver, true, false, true, true)]
    public async Task PolicySeparatesActionsTenantAndMfa(string role, string grant, string policy, bool tenant, bool limited, bool mfa, bool expected)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOrqelithJwt(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test",
            ["Jwt:Key"] = new string('k', 40)
        }).Build());
        using var provider = services.BuildServiceProvider();
        var claims = new List<Claim>{
new(ClaimTypes.Role,role),
new(Permissions.ClaimType,grant)
};
        if (tenant)
            claims.Add(new("org_id", Guid.NewGuid().ToString()));
        if (limited)
            claims.Add(new(PasswordChangeRestriction.Claim, "true"));
        if (mfa)
        {
            claims.Add(new("amr", "mfa"));
            claims.Add(new("mfa_ts", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()));
        }
        Assert.Equal(expected, (await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, "test")), null, policy)).Succeeded);
    }
}
