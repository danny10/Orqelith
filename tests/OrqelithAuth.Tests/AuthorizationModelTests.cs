using System;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using Xunit;
namespace OrqelithAuth.Tests;

public class AuthorizationModelTests
{
    [Fact]
    public void LegacyAdministrator_NoEsAdministradorGlobal()
    {
        Assert.NotEqual(Roles.Administrador, Roles.AdministradorGlobal);
        Assert.NotEqual(Roles.Administrador, Roles.AdministradorEmpresa);
    }
    [Fact]
    public void OperadorNoPuedeRecibirPermisosAdministrativos()
    {
        Assert.DoesNotContain(Permissions.UsuariosManage, Permissions.OperatorAllowlist);
        Assert.DoesNotContain(Permissions.OrganizacionesManage, Permissions.OperatorAllowlist);
        Assert.DoesNotContain(Permissions.ClientesWrite, Permissions.OperatorAllowlist);
        Assert.True(Permissions.BusinessPermissions.Contains(Permissions.ClientesWrite));
    }
    [Theory]
    [InlineData(Roles.AdministradorEmpresa, true, false, true)]
    [InlineData(Roles.AdministradorGlobal, true, false, false)]
    [InlineData(Roles.AdministradorGlobal, true, true, true)]
    [InlineData(Roles.AdministradorEmpresa, false, false, false)]
    public async Task BusinessPolicy_MfaOptionalForCompanyButTenantStillRequired(string role, bool tenant, bool mfa, bool allowed)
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
new(Permissions.ClaimType, Permissions.ClientesWrite)
};
        if (tenant)
            claims.Add(new("org_id", Guid.NewGuid().ToString()));
        if (mfa)
        {
            claims.Add(new("amr", "mfa"));
            claims.Add(new("mfa_ts", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString()));
        }
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, Permissions.ClientesWrite);
        Assert.Equal(allowed, result.Succeeded);
    }
}
