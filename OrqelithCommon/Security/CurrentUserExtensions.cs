using System;
using System.Security.Claims;
using OrqelithCommon.Exceptions;

namespace OrqelithCommon.Security;

public static class CurrentUserExtensions
{
    public static Guid RequiredUserId(this ClaimsPrincipal user)
    {
        var claim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(claim, out var id))
            throw new UnauthorizedAppException("La identidad del usuario no es válida.");
        return id;
    }
}
