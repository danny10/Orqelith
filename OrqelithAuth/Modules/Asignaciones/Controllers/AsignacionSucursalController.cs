using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Services;
using BusinessRoles = OrqelithCommon.Constants.Roles;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Estructura;

[ApiController]
[Route("api/estructura/sucursales/{sucursalId:guid}/asignaciones")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AsignacionSucursalController(IAsignacionSucursalService service) : ControllerBase
{
    private bool Contexto(out Guid org, out Guid ctx) => User.TryBusinessContext(out org, out ctx);

    [HttpPost("buscar")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [Authorize(Roles = BusinessRoles.AdministradorEmpresa + "," + BusinessRoles.AdministradorGlobal)]
    public async Task<IActionResult> Search(Guid sucursalId, [FromBody] AssignmentsListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.GetAsync(org, ctx, sucursalId, request, ct));
    }

    [HttpPost("listar")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [Authorize(Roles = BusinessRoles.AdministradorEmpresa + "," + BusinessRoles.AdministradorGlobal)]
    public async Task<ActionResult<AsignacionesSucursalDto>> Listar(Guid sucursalId, [FromBody] AssignmentsListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Listar(org, ctx, sucursalId, request.Pagina, ct, request.TamanoPagina, request.Id, request.Busqueda));
    }

    [HttpPatch("{usuarioId:guid}")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [Authorize(Roles = BusinessRoles.AdministradorEmpresa + "," + BusinessRoles.AdministradorGlobal)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Cambiar(Guid sucursalId, Guid usuarioId, CambiarAsignacionSucursalDto dto, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx) || dto.OrganizacionId != org || dto.ContextoId != ctx)
            return Forbid();
        await service.Cambiar(org, User.RequiredUserId(), sucursalId, usuarioId, dto, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }

    // No arbitrary user id: only the authenticated user's own assignment is checked.
    [HttpGet("propia")]
    [Authorize(Roles = BusinessRoles.Operador + "," + BusinessRoles.Consulta)]
    public async Task<IActionResult> Propia(Guid sucursalId, CancellationToken ct)
    {
        if (!Contexto(out var org, out _))
            return Forbid();
        return await service.TieneAsignacionVigente(org, User.RequiredUserId(), sucursalId, ct) ? NoContent() : Forbid();
    }
}
