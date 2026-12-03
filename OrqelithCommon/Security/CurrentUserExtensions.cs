using System;
using System.Security.Claims;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Constants;

namespace OrqelithCommon.Security;

public static class CurrentUserExtensions
{
    // Role classification only: callers must still enforce permission, MFA and context.
    public static bool HasAdministrativeRole(this ClaimsPrincipal user) =>
        user.IsInRole(Roles.AdministradorEmpresa) || user.IsInRole(Roles.AdministradorGlobal);

    public static Guid RequiredUserId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(claim, out var id))
            throw new UnauthorizedAppException("La identidad del usuario no es válida.");
        return id;
    }
    public static bool TryBusinessContext(this ClaimsPrincipal user, out Guid org, out Guid context)
    {
        var hasOrganization = Guid.TryParse(user.FindFirst("org_id")?.Value, out org);
        var hasContext = Guid.TryParse(user.FindFirst("ctx")?.Value, out context);
        return hasOrganization && hasContext && org != Guid.Empty && context != Guid.Empty && !PasswordChangeRestriction.IsRequired(user);
    }
}
