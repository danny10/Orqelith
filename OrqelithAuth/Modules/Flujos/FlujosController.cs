using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Flujos.Dto;
using OrqelithAuth.Modules.Flujos.Services;
using OrqelithCommon.Security;
using BusinessRoles = global::OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Flujos;

[ApiController]
[Route("api/flujos")]
[Authorize(Policy = Permissions.FlujosAccess)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FlujosController(FlujosService service, IAuthorizationService auth) : ControllerBase
{
    private bool Contexto(out Guid org, out Guid ctx)
    {
        var o = Guid.TryParse(User.FindFirst("org_id")?.Value, out org);
        var c = Guid.TryParse(User.FindFirst("ctx")?.Value, out ctx);
        return o && c && org != Guid.Empty && ctx != Guid.Empty && !PasswordChangeRestriction.IsRequired(User);
    }
    private bool Matches(Guid org, Guid ctx) => Contexto(out var actualOrg, out var actualCtx) && org == actualOrg && ctx == actualCtx;
    private async Task<bool> Allowed(string policy) => (await auth.AuthorizeAsync(User, null, policy)).Succeeded;
    private async Task<bool> Admin() => (User.IsInRole(BusinessRoles.AdministradorEmpresa) || User.IsInRole(BusinessRoles.AdministradorGlobal)) && await Allowed(Permissions.UsuariosManage);

    [HttpGet("reglas")]
    public async Task<IActionResult> Reglas([FromQuery] int pagina = 1, CancellationToken ct = default, [FromQuery] string? busqueda = null, [FromQuery] int tamanoPagina = 50)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Reglas(org, ctx, pagina, await Admin(), ct, busqueda, tamanoPagina));
    }
    [HttpGet("solicitudes")]
    public async Task<IActionResult> Solicitudes([FromQuery] int pagina = 1, CancellationToken ct = default, [FromQuery] string? busqueda = null, [FromQuery] string? estado = null, [FromQuery] int tamanoPagina = 50)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Solicitudes(org, ctx, User.RequiredUserId(), await Admin(), pagina, ct, busqueda, estado, tamanoPagina));
    }
    [HttpGet("responsables")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> Responsables([FromQuery] int pagina = 1, CancellationToken ct = default, [FromQuery] int tamanoPagina = 50)
    {
        if (!Contexto(out var org, out var ctx) || !await Admin())
            return Forbid();
        return Ok(await service.Responsables(org, ctx, pagina, ct, tamanoPagina));
    }
    [HttpPut("reglas")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> Guardar(GuardarReglaDto dto, CancellationToken ct)
    {
        if (!Matches(dto.OrganizacionId, dto.ContextoId) || !await Admin())
            return Forbid();
        return Ok(await service.Guardar(dto.OrganizacionId, User.RequiredUserId(), dto, HttpContext.TraceIdentifier, ct));
    }
    [HttpPost("solicitudes")]
    [Authorize(Policy = Permissions.FlujosSolicitar)]
    public async Task<IActionResult> Crear(CrearSolicitudDto dto, CancellationToken ct)
    {
        if (!Matches(dto.OrganizacionId, dto.ContextoId))
            return Forbid();
        return Ok(await service.Crear(dto.OrganizacionId, User.RequiredUserId(), dto, HttpContext.TraceIdentifier, ct));
    }
    [HttpPut("solicitudes/{id:guid}/decision")]
    public async Task<IActionResult> Resolver(Guid id, ResolverSolicitudDto dto, CancellationToken ct)
    {
        if (!Matches(dto.OrganizacionId, dto.ContextoId))
            return Forbid();
        var admin = await Admin();
        if ((dto.Accion is "aprobar" or "rechazar") && !await Allowed(Permissions.FlujosResolver))
            return Forbid();
        if (dto.Accion == "reasignar" && !admin)
            return Forbid();
        if (dto.Accion == "cancelar" && !admin && !await Allowed(Permissions.FlujosSolicitar))
            return Forbid();
        return Ok(await service.Resolver(dto.OrganizacionId, User.RequiredUserId(), id, dto, admin, HttpContext.TraceIdentifier, ct));
    }
}
