using System;
using System.Linq;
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
}
