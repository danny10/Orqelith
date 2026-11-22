using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using OrqelithCobros.Modules.Cobros.Controllers;
using OrqelithCobros.Modules.Pagos.Controllers;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public class AuthorizationTests
{
    [Theory]
    [InlineData(typeof(CobrosController))]
    [InlineData(typeof(PagosController))]
    public void TodosLosEndpointsCobros_ExigenAutenticacion(Type controlador)
    {
        Assert.NotNull(controlador.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Theory]
    [InlineData("RegistrarAbono")]
    [InlineData("RegistrarPagoTotal")]
    public void RegistrarMovimientos_ExigePermisoPago(string nombreMetodo)
    {
        var action = typeof(PagosController).GetMethod(nombreMetodo)!;
        var authorize = action.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal(Permissions.PagosWrite, authorize!.Policy);
    }
}
