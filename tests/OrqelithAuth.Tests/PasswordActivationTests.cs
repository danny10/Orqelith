using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;
namespace OrqelithAuth.Tests;

public sealed class PasswordActivationTests
{
    [Fact]
    public void InitialToken_HasNoBusinessClaims()
    {
        var jwt = new JwtFunctions(Options.Create(new JwtOptions
        {
            Key = new string('k', 48),
            Issuer = "test",
            Audience = "test"
        }));
        var user = new Usuario
        {
            Id = Guid.NewGuid(),
            Email = "test@example.test",
            ActivacionAdministrativa = true,
            CambioContrasenaPendiente = true
        };
        Assert.True(user.AccesoHabilitado);
        Assert.False(user.EmailConfirmed);
        var (token, _) = jwt.CreateAccessToken(user, ["AdministradorGlobal"], Guid.NewGuid(), Guid.NewGuid(), ["auditoria.read"]);
        var claims = new JwtSecurityTokenHandler().ReadJwtToken(token).Claims.ToArray();
        Assert.Contains(claims, c => c.Type == PasswordChangeRestriction.Claim && c.Value == "true");
        Assert.DoesNotContain(claims, c => c.Type == ClaimTypes.Role || c.Type == Permissions.ClaimType || c.Type == "org_id");
        user.CambioContrasenaPendiente = false;
        var (normal, _) = jwt.CreateAccessToken(user, ["Operador"], Guid.NewGuid(), Guid.NewGuid());
        Assert.Contains(new JwtSecurityTokenHandler().ReadJwtToken(normal).Claims, c => c.Type == ClaimTypes.Role && c.Value == "Operador");
    }
    [Theory]
    [InlineData("POST", "/api/auth/password/change", true)]
    [InlineData("GET", "/api/auth/session/validate", true)]
    [InlineData("POST", "/api/auth/logout", true)]
    [InlineData("POST", "/api/auth/contexto/123", false)]
    [InlineData("GET", "/api/organizaciones", false)]
    [InlineData("GET", "/api/auth/password/change", false)]
    [InlineData("POST", "/api/auth/mfa/enable", false)]
    public void RestrictedPaths_OnlyAllowSecurityCompletion(string method, string path, bool allowed) => Assert.Equal(allowed, PasswordChangeRestriction.AllowsAuthRequest(method, path));
    [Fact]
    public void Geography_ValidatesHierarchy()
    {
        RegistrationGeography.Validate("CO", "Atlántico", "Barranquilla");
        Assert.Throws<BusinessException>(() => RegistrationGeography.Validate("CO", "Atlántico", "Ciudad inexistente XYZ"));
        Assert.Throws<BusinessException>(() => RegistrationGeography.Validate(null, "Atlántico", "Barranquilla"));
        Assert.Throws<BusinessException>(() => RegistrationGeography.Validate("MX", "Atlántico", "Barranquilla"));
    }
}
