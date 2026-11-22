using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithAuth.Modules.Roles.Controllers;
using OrqelithAuth.Modules.Users.Controllers;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public class AuthorizationTests
{
    [Theory]
    [InlineData("Register")]
    [InlineData("Login")]
    [InlineData("Refresh")]
    public void EndpointsPublicos_SonAllowAnonymous(string metodo)
    {
        var action = typeof(AuthController).GetMethod(metodo)!;
        Assert.NotNull(action.GetCustomAttribute<AllowAnonymousAttribute>());
    }

    [Fact]
    public void ConsultarUsuario_RequiereAuthorize()
    {
        Assert.NotNull(typeof(UsuariosController).GetCustomAttribute<AuthorizeAttribute>());
    }

    [Fact]
    public void ListarRoles_RequierePermisoGestionUsuarios()
    {
        var attr = typeof(RolesController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(attr);
        Assert.Equal(Permissions.UsuariosManage, attr!.Policy);
    }
}
