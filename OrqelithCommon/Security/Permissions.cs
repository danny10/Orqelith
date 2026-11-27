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
    public const string CobrosCreate = "cobros.create";
    public const string CobrosUpdate = "cobros.update";
    public const string PagosTotal = "pagos.total";
    public const string PagosAbono = "pagos.abono";
    public const string FlujosSolicitar = "flujos.solicitar";
    public const string FlujosResolver = "flujos.resolver";
    public const string FlujosAccess = "flujos.access"; // derived policy, never assigned
    public const string UsuariosManage = "usuarios.manage";
    public const string OrganizacionesManage = "organizaciones.manage";
    public const string AuditoriaRead = "auditoria.read";
    public const string ClaimType = "orq_permission";
    public static readonly string[] OperatorAllowlist =
        {
ClientesRead,
CobrosRead,
CobrosWrite,
PagosRead,
PagosWrite,
CobrosCreate,
CobrosUpdate,
PagosTotal,
PagosAbono,
FlujosSolicitar,
FlujosResolver
};
    public static readonly string[] ConsultaAllowlist = {
ClientesRead,
CobrosRead,
PagosRead
};
    public static readonly string[] BusinessPermissions =
        {
ClientesRead,
ClientesWrite,
CobrosRead,
CobrosWrite,
PagosRead,
PagosWrite,
UsuariosManage
};
    public static readonly string[] GlobalPermissions =
        BusinessPermissions.Concat(new[] {
OrganizacionesManage,
AuditoriaRead
}).Distinct(StringComparer.Ordinal).ToArray();
    // Policy names include optional granular operator grants, without changing existing admin JWT claims.
    public static readonly string[] PolicyNames = GlobalPermissions.Concat(OperatorAllowlist).Append(FlujosAccess)
        .Distinct(StringComparer.Ordinal).ToArray();

    public static string? LegacyGrantForAction(string action) => action switch
    {
        CobrosCreate or CobrosUpdate => CobrosWrite,
        PagosTotal or PagosAbono => PagosWrite,
        _ => null
    };

    public static bool HasPolicyGrant(this ClaimsPrincipal principal, string policy) =>
        policy == FlujosAccess ? (principal.HasPolicyGrant(FlujosSolicitar) || principal.HasPolicyGrant(FlujosResolver)) :
        principal.HasPermission(policy) ||
        ((policy is FlujosSolicitar or FlujosResolver) && principal.HasPermission(UsuariosManage) &&
         (principal.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorEmpresa) || principal.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorGlobal))) ||
        (LegacyGrantForAction(policy) is string legacy && principal.HasPermission(legacy));

    public static bool HasPermission(this ClaimsPrincipal principal, string permission) =>
        principal.HasClaim(ClaimType, permission);
}
