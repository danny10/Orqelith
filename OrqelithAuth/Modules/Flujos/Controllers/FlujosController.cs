using OrqelithAuth.Modules.Flujos.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Flujos.Dto;
using OrqelithAuth.Modules.Flujos.Services;
using OrqelithCommon.Security;
using BusinessRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Flujos;

[ApiController]
[Route("api/flujos")]
[Authorize(Policy = Permissions.FlujosAccess)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class FlujosController(IFlujosService service, IAuthorizationService auth) : ControllerBase
{
    private bool Contexto(out Guid org, out Guid ctx) => User.TryBusinessContext(out org, out ctx);
    private bool Matches(Guid org, Guid ctx) => Contexto(out var actualOrg, out var actualCtx) && org == actualOrg && ctx == actualCtx;
    private async Task<bool> Allowed(string policy) => (await auth.AuthorizeAsync(User, null, policy)).Succeeded;
    private async Task<bool> Admin() => User.HasAdministrativeRole() && await Allowed(Permissions.UsuariosManage);

    [HttpPost("reglas/buscar")]
    public async Task<IActionResult> SearchRules([FromBody] RulesListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.SearchRules(org, ctx, await Admin(), request, ct));
    }
    [HttpPost("solicitudes/buscar")]
    public async Task<IActionResult> SearchRequests([FromBody] RequestsListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.SearchRequests(org, ctx, User.RequiredUserId(), await Admin(), request, ct));
    }
    [HttpPost("responsables/buscar")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> SearchReviewers([FromBody] ReviewersListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx) || !await Admin())
            return Forbid();
        return Ok(await service.SearchReviewers(org, ctx, request, ct));
    }

    [HttpPost("reglas/listar")]
    [ProducesResponseType(typeof(PaginaFlujoDto<ReglaDto>), 200)]
    public async Task<IActionResult> Reglas([FromBody] RulesListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Reglas(org, ctx, request.Pagina, await Admin(), ct, request.Busqueda, request.TamanoPagina, request.Codigo, request.Activa));
    }
    [HttpPost("solicitudes/listar")]
    [ProducesResponseType(typeof(PaginaFlujoDto<SolicitudDto>), 200)]
    public async Task<IActionResult> Solicitudes([FromBody] RequestsListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Solicitudes(org, ctx, User.RequiredUserId(), await Admin(), request.Pagina, ct, request.Busqueda, request.Estado, request.TamanoPagina, request.Id));
    }
    [HttpPost("responsables/listar")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [ProducesResponseType(typeof(PaginaFlujoDto<ResponsableDto>), 200)]
    public async Task<IActionResult> Responsables([FromBody] ReviewersListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx) || !await Admin())
            return Forbid();
        return Ok(await service.Responsables(org, ctx, request.Pagina, ct, request.TamanoPagina, request.UsuarioId, request.Busqueda));
    }
    [HttpPost("reglas")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [ProducesResponseType(typeof(ReglaDto), 201)]
    public async Task<IActionResult> CreateRule(GuardarReglaDto dto, CancellationToken ct)
    {
        if (!Matches(dto.OrganizacionId, dto.ContextoId) || !await Admin())
            return Forbid();
        if (dto.Version.HasValue)
            return BadRequest(new
            {
                detail = "La creación no admite versión existente."
            });
        return StatusCode(201, await service.Guardar(dto.OrganizacionId, User.RequiredUserId(), dto, HttpContext.TraceIdentifier, ct));
    }
    [HttpPatch("reglas")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [ProducesResponseType(typeof(ReglaDto), 200)]
    public async Task<IActionResult> Guardar(GuardarReglaDto dto, CancellationToken ct)
    {
        if (!Matches(dto.OrganizacionId, dto.ContextoId) || !await Admin())
            return Forbid();
        if (!dto.Version.HasValue || dto.Version == Guid.Empty)
            return BadRequest(new
            {
                detail = "Versión obligatoria."
            });
        return Ok(await service.Guardar(dto.OrganizacionId, User.RequiredUserId(), dto, HttpContext.TraceIdentifier, ct));
    }
    [HttpPost("solicitudes")]
    [Authorize(Policy = Permissions.FlujosSolicitar)]
    [ProducesResponseType(typeof(SolicitudDto), 200)]
    public async Task<IActionResult> Crear(CrearSolicitudDto dto, CancellationToken ct)
    {
        if (!Matches(dto.OrganizacionId, dto.ContextoId))
            return Forbid();
        return Ok(await service.Crear(dto.OrganizacionId, User.RequiredUserId(), dto, HttpContext.TraceIdentifier, ct));
    }
    [HttpPut("solicitudes/{id:guid}/decision")]
    [ProducesResponseType(typeof(SolicitudDto), 200)]
    public async Task<IActionResult> Resolver(Guid id, ResolverSolicitudDto dto, CancellationToken ct)
    {
        if (!Matches(dto.OrganizacionId, dto.ContextoId))
            return Forbid();
        var admin = await Admin();
        if ((dto.Accion is FlujoAction.Approve or FlujoAction.Reject) && !await Allowed(Permissions.FlujosResolver))
            return Forbid();
        if (dto.Accion == FlujoAction.Reassign && !admin)
            return Forbid();
        if (dto.Accion == FlujoAction.Cancel && !admin && !await Allowed(Permissions.FlujosSolicitar))
            return Forbid();
        return Ok(await service.Resolver(dto.OrganizacionId, User.RequiredUserId(), id, dto, admin, HttpContext.TraceIdentifier, ct));
    }
}
