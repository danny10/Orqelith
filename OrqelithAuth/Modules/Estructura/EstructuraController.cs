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
[Route("api/estructura")]
[Authorize(Policy = Permissions.UsuariosManage)]
[Authorize(Roles = BusinessRoles.AdministradorEmpresa + "," + BusinessRoles.AdministradorGlobal)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EstructuraController(EstructuraService service) : ControllerBase
{
    private bool Contexto(out Guid org, out Guid ctx)
    {
        var o = Guid.TryParse(User.FindFirst("org_id")?.Value, out org);
        var c = Guid.TryParse(User.FindFirst("ctx")?.Value, out ctx);
        return o && c && org != Guid.Empty && ctx != Guid.Empty && !PasswordChangeRestriction.IsRequired(User);
    }
    [HttpGet("unidades")]
    public async Task<ActionResult<UnidadesContextoDto>> Listar([FromQuery] string tipo, [FromQuery] int pagina = 1, CancellationToken ct = default, [FromQuery] int tamanoPagina = 50)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Listar(org, ctx, tipo, pagina, ct, tamanoPagina));
    }
    [HttpPost("unidades")]
    public async Task<ActionResult<UnidadDto>> Crear(CrearUnidadDto dto, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx) || dto.OrganizacionId != org || dto.ContextoId != ctx)
            return Forbid();
        return StatusCode(201, await service.Crear(org, User.RequiredUserId(), dto, HttpContext.TraceIdentifier, ct));
    }
    [HttpPut("unidades/{id:guid}")]
    public async Task<ActionResult<UnidadDto>> Actualizar(Guid id, ActualizarUnidadDto dto, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx) || dto.OrganizacionId != org || dto.ContextoId != ctx)
            return Forbid();
        return Ok(await service.Actualizar(org, User.RequiredUserId(), id, dto, HttpContext.TraceIdentifier, ct));
    }
}
