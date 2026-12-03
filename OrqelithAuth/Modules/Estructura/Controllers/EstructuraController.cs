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
public sealed class EstructuraController(IEstructuraService service) : ControllerBase
{
    private bool Contexto(out Guid org, out Guid ctx) => User.TryBusinessContext(out org, out ctx);
    [HttpPost("unidades/buscar")]
    public async Task<IActionResult> Search([FromBody] UnitsListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.GetAsync(org, ctx, request, ct));
    }
    [HttpPost("unidades/listar")]
    public async Task<ActionResult<UnidadesContextoDto>> Listar([FromBody] UnitsListDto request, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx))
            return Forbid();
        return Ok(await service.Listar(org, ctx, request.Tipo, request.Pagina, ct, request.TamanoPagina, request.Id, request.Busqueda, request.Activa));
    }
    [HttpPost("unidades")]
    [ProducesResponseType(typeof(UnidadDto), 201)]
    public async Task<ActionResult<UnidadDto>> Crear(CrearUnidadDto dto, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx) || dto.OrganizacionId != org || dto.ContextoId != ctx)
            return Forbid();
        return StatusCode(201, await service.Crear(org, User.RequiredUserId(), dto, HttpContext.TraceIdentifier, ct));
    }
    [HttpPatch("unidades/{id:guid}")]
    public async Task<ActionResult<UnidadDto>> Actualizar(Guid id, ActualizarUnidadDto dto, CancellationToken ct)
    {
        if (!Contexto(out var org, out var ctx) || dto.OrganizacionId != org || dto.ContextoId != ctx)
            return Forbid();
        return Ok(await service.Actualizar(org, User.RequiredUserId(), id, dto, HttpContext.TraceIdentifier, ct));
    }
}
