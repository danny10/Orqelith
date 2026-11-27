using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Personal;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class PersonalAccountTests
{
    [Fact]
    public void ExistingAccountDoesNotBecomePersonalByDefault() => Assert.False(new Usuario().CuentaPersonal);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PersonalJwtNeverCarriesBusinessClaims(bool pending)
    {
        var jwt = new JwtFunctions(Options.Create(new JwtOptions
        {
            Issuer = "test",
            Audience = "test",
            Key = new string('X', 64)
        }));
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            CuentaPersonal = true,
            CambioContrasenaPendiente = pending
        };
        var result = jwt.CreateAccessToken(user, new[] { "AdministradorGlobal" }, Guid.NewGuid(), Guid.NewGuid(), new[] { Permissions.UsuariosManage });
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(result.Token).Claims.ToArray();
        Assert.DoesNotContain(claims, c => c.Type is ClaimTypes.Role or "role" or "org_id" || c.Type == Permissions.ClaimType);
        Assert.Equal(pending, claims.Any(c => c.Type == PasswordChangeRestriction.Claim));
    }

    [Fact]
    public void PersonalAccountManagementRequiresGlobalRoleAndPermission()
    {
        var attr = Assert.Single(typeof(CuentasPersonalesController).GetCustomAttributes(typeof(AuthorizeAttribute), false).Cast<AuthorizeAttribute>());
        Assert.Equal("AdministradorGlobal", attr.Roles);
        Assert.Equal(Permissions.UsuariosManage, attr.Policy);
    }
}
