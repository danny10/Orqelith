using Microsoft.AspNetCore.Authorization;
using OrqelithAuth.Modules.Estructura;
using OrqelithAuth.Modules.Estructura.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class StructureTests
{
    [Theory]
    [InlineData("sucursal", true)]
    [InlineData("departamento", true)]
    [InlineData("centro-costo", true)]
    [InlineData("personal", false)]
    [InlineData(null, false)]
    public void TypesAreExplicit(string? type, bool valid) => Assert.Equal(valid, EstructuraService.TipoValido(type));

    [Fact]
    public void CodeIsCanonical() => Assert.Equal("BOD_01-A", OrqelithCommon.Helpers.CodeNormalizer.Normalize(" bod_01-a "));

    [Theory]
    [InlineData("")]
    [InlineData("#ABC")]
    [InlineData("A B")]
    [InlineData("ñ")]
    public void InvalidCodeIsRejected(string code) => Assert.Throws<BusinessException>(() => OrqelithCommon.Helpers.CodeNormalizer.Normalize(code));

    [Fact]
    public void AllEndpointsRequireAdministratorAndManagementPolicy()
    {
        var attributes = typeof(EstructuraController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().ToArray();
        Assert.Contains(attributes, a => a.Policy == Permissions.UsuariosManage);
        Assert.Contains(attributes, a => a.Roles == Roles.AdministradorEmpresa + "," + Roles.AdministradorGlobal);
    }
}
