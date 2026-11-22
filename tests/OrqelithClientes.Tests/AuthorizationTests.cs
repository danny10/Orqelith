using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using OrqelithClientes.Modules.Empresas.Controllers;
using OrqelithClientes.Modules.Personas.Controllers;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithClientes.Tests;

public class AuthorizationTests
{
    [Theory]
    [InlineData(typeof(EmpresasController))]
    [InlineData(typeof(PersonasController))]
    public void ControllersClientes_RequierenToken(Type controller)
    {
        Assert.NotNull(controller.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Theory]
    [InlineData(typeof(EmpresasController), "Create")]
    [InlineData(typeof(EmpresasController), "Update")]
    [InlineData(typeof(PersonasController), "Create")]
    [InlineData(typeof(PersonasController), "Update")]
    public void EscrituraClientes_RequierePermisoEscritura(Type controller, string method)
    {
        var authorize = controller.GetMethod(method)?.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal(Permissions.ClientesWrite, authorize!.Policy);
    }
}
