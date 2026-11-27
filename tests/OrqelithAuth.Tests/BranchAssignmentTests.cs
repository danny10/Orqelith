using Microsoft.AspNetCore.Authorization;
using OrqelithAuth.Modules.Estructura;
using OrqelithAuth.Modules.Estructura.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class BranchAssignmentTests
{
    [Theory]
    [InlineData(Roles.Operador, true)]
    [InlineData(Roles.Consulta, true)]
    [InlineData(Roles.AdministradorEmpresa, false)]
    [InlineData(Roles.AdministradorGlobal, false)]
    [InlineData(Roles.Administrador, false)]
    [InlineData(null, false)]
    public void EligibleRoles(string? role, bool expected) => Assert.Equal(expected, AsignacionSucursalService.RolAsignable(role));

    [Theory]
    [InlineData(nameof(AsignacionSucursalController.Listar))]
    [InlineData(nameof(AsignacionSucursalController.Cambiar))]
    public void AdministrationRequiresExistingManagePolicy(string method)
    {
        var attributes = typeof(AsignacionSucursalController).GetMethod(method)!.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>();
        Assert.Contains(attributes, a => a.Policy == Permissions.UsuariosManage);
        Assert.Contains(attributes, a => a.Roles == Roles.AdministradorEmpresa + "," + Roles.AdministradorGlobal);
    }
}
