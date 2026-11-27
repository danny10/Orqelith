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
    [InlineData(nameof(CobrosController.Create), Permissions.CobrosCreate)]
    [InlineData(nameof(CobrosController.Update), Permissions.CobrosUpdate)]
    public void Cobros_ExigePermisoPorOperacion(string method, string policy)
    {
        Assert.Equal(policy, typeof(CobrosController).GetMethod(method)!.GetCustomAttribute<AuthorizeAttribute>()!.Policy);
    }

    [Theory]
    [InlineData(typeof(CobrosController))]
    [InlineData(typeof(PagosController))]
    public void TodosLosEndpointsCobros_ExigenAutenticacion(Type controlador)
    {
        Assert.NotNull(controlador.GetCustomAttribute<AuthorizeAttribute>());
    }

    [Theory]
    [InlineData("RegistrarAbono", Permissions.PagosAbono)]
    [InlineData("RegistrarPagoTotal", Permissions.PagosTotal)]
    public void RegistrarMovimientos_ExigePermisoPago(string nombreMetodo, string policy)
    {
        var action = typeof(PagosController).GetMethod(nombreMetodo)!;
        var authorize = action.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal(policy, authorize!.Policy);
    }
}
