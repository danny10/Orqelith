using System;
using System.Security.Claims;
namespace OrqelithCommon.Security;
/// <summary>A signed limited-session claim. It grants no business permissions.</summary>
public static class PasswordChangeRestriction
{
    public const string Claim = "pwd_change_required";
    public static bool IsRequired(ClaimsPrincipal? principal) => principal?.HasClaim(Claim, "true") == true;
    public static bool AllowsAuthRequest(string method, string? path) => (method, path?.ToLowerInvariant()) switch
    {
        ("POST", "/api/auth/password/change") => true,
        ("POST", "/api/auth/logout") => true,
        ("POST", "/api/auth/logout-all") => true,
        ("POST", "/api/auth/session/activity") => true,
        ("GET", "/api/auth/session/validate") => true,
        _ => false
    };
}
