using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class GranularPermissionTests
{
    [Theory]
    [InlineData(Permissions.CobrosWrite, Permissions.CobrosCreate, true)]
    [InlineData(Permissions.CobrosWrite, Permissions.CobrosUpdate, true)]
    [InlineData(Permissions.CobrosCreate, Permissions.CobrosUpdate, false)]
    [InlineData(Permissions.CobrosUpdate, Permissions.CobrosCreate, false)]
    [InlineData(Permissions.CobrosCreate, Permissions.CobrosWrite, false)]
    [InlineData(Permissions.PagosWrite, Permissions.PagosTotal, true)]
    [InlineData(Permissions.PagosWrite, Permissions.PagosAbono, true)]
    [InlineData(Permissions.PagosAbono, Permissions.PagosTotal, false)]
    [InlineData(Permissions.PagosTotal, Permissions.PagosAbono, false)]
    [InlineData(Permissions.PagosAbono, Permissions.PagosAbono, true)]
    [InlineData(Permissions.PagosAbono, Permissions.ClientesWrite, false)]
    public async Task ActionPolicy_PreservesLegacyAndSeparatesOperations(string grant, string policy, bool expected)
    {
        Assert.Equal(expected, await Allowed(grant, policy));
    }

    [Fact]
    public async Task ActionPolicy_PreservesTenantAndMfaBoundaries()
    {
        Assert.False(await Allowed(Permissions.CobrosCreate, Permissions.CobrosCreate, tenant: false));
        Assert.False(await Allowed(Permissions.CobrosCreate, Permissions.CobrosCreate, limited: true));
        Assert.False(await Allowed(Permissions.CobrosWrite, Permissions.CobrosCreate, role: Roles.AdministradorGlobal));
        Assert.True(await Allowed(Permissions.CobrosWrite, Permissions.CobrosCreate, role: Roles.AdministradorGlobal, mfa: true));
        Assert.DoesNotContain(Permissions.ClientesWrite, Permissions.OperatorAllowlist);
        Assert.DoesNotContain(Permissions.UsuariosManage, Permissions.OperatorAllowlist);
    }

    private static async Task<bool> Allowed(string grant, string policy, bool tenant = true,
        bool limited = false, string role = Roles.Operador, bool mfa = false)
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
        var claims = new List<Claim> {
new(ClaimTypes.Role, role),
new(Permissions.ClaimType, grant)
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
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        return (await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(principal, null, policy)).Succeeded;
    }
}
