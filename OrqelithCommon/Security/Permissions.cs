using System;
using System.Linq;
using System.Security.Claims;
namespace OrqelithCommon.Security;
public static class Permissions
{
    public const string ClientesRead = "clientes.read";
    public const string ClientesWrite = "clientes.write";
    public const string CobrosRead = "cobros.read";
    public const string CobrosWrite = "cobros.write";
    public const string PagosRead = "pagos.read";
    public const string PagosWrite = "pagos.write";
    public const string UsuariosManage = "usuarios.manage";
    public const string OrganizacionesManage = "organizaciones.manage";
    public const string AuditoriaRead = "auditoria.read";
    public const string ClaimType = "orq_permission";
    public static readonly string[] OperatorAllowlist =
        { ClientesRead, CobrosRead, CobrosWrite, PagosRead, PagosWrite };
    public static readonly string[] ConsultaAllowlist = { ClientesRead, CobrosRead, PagosRead };
    public static readonly string[] BusinessPermissions =
        { ClientesRead, ClientesWrite, CobrosRead, CobrosWrite, PagosRead, PagosWrite, UsuariosManage };
    public static readonly string[] GlobalPermissions =
        BusinessPermissions.Concat(new[] { OrganizacionesManage, AuditoriaRead }).Distinct(StringComparer.Ordinal).ToArray();
    public static bool HasPermission(this ClaimsPrincipal principal, string permission) =>
        principal.HasClaim(ClaimType, permission);
}
