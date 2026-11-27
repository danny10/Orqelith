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
public sealed class AsignacionSucursalController(AsignacionSucursalService service) : ControllerBase
{
    private bool Contexto(out Guid org, out Guid ctx)
    {
        var o = Guid.TryParse(User.FindFirst("org_id")?.Value, out org);
        var c = Guid.TryParse(User.FindFirst("ctx")?.Value, out ctx);
        return o && c && org != Guid.Empty && ctx != Guid.Empty && !PasswordChangeRestriction.IsRequired(User);
    }

    [HttpGet]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [Authorize(Roles = BusinessRoles.AdministradorEmpresa + "," + BusinessRoles.AdministradorGlobal)]
    public async Task<ActionResult<AsignacionesSucursalDto>> Listar(Guid sucursalId, [FromQuery] int pagina = 1, CancellationToken ct = default, [FromQuery] int tamanoPagina = 25)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Listar(org, ctx, sucursalId, pagina, ct, tamanoPagina));
    }

    [HttpPut("{usuarioId:guid}")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [Authorize(Roles = BusinessRoles.AdministradorEmpresa + "," + BusinessRoles.AdministradorGlobal)]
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
