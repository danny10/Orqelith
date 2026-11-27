using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Constants;
using OrqelithCommon.Exceptions;
namespace OrqelithCommon.Security;

public interface ITenantScope
{
    Guid? OrganizationId
    {
        get;
    }
    Guid? ActorId
    {
        get;
    }
    bool IsGlobal
    {
        get;
    }
    Guid RequireOrganization();
}
public sealed class HttpTenantScope : ITenantScope
{
    private readonly IHttpContextAccessor _http;
    public HttpTenantScope(IHttpContextAccessor http) => _http = http;
    private ClaimsPrincipal? User => _http.HttpContext?.User;
    public Guid? OrganizationId => Guid.TryParse(User?.FindFirst("org_id")?.Value, out var id)
        && id != Guid.Empty ? id : null;
    public Guid? ActorId => Guid.TryParse(User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id)
        ? id : null;
    public bool IsGlobal => User?.IsInRole(Roles.AdministradorGlobal) == true;
    public Guid RequireOrganization() => OrganizationId ?? throw new UnauthorizedAppException(
        "Seleccione primero una organización autorizada con api/auth/contexto/{organizacionId}.");
}
// Sin contexto HTTP, las consultas tenant fallan cerradas; nunca se usa un bypass de desarrollo.
public sealed class DenyTenantScope : ITenantScope
{
    public Guid? OrganizationId => null;
    public Guid? ActorId => null;
    public bool IsGlobal => false;
    public Guid RequireOrganization() => throw new UnauthorizedAppException("Falta contexto de organización.");
}
