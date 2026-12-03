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
[Route("api/estructura/sucursales/propias")]
[Authorize(Roles = BusinessRoles.Operador + "," + BusinessRoles.Consulta)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SucursalesPropiasController(IAsignacionSucursalService service) : ControllerBase
{
    [HttpPost("buscar")]
    public async Task<IActionResult> Search([FromBody] AssignmentsListDto request, CancellationToken ct)
    {
        if (!User.TryBusinessContext(out var org, out var ctx))
            return Forbid();
        return Ok(await service.GetOwnAsync(org, ctx, User.RequiredUserId(), request, ct));
    }

    [HttpPost("listar")]
    public async Task<ActionResult<SucursalesPropiasDto>> Listar([FromBody] AssignmentsListDto request, CancellationToken ct)
    {
        if (!User.TryBusinessContext(out var org, out var ctx))
            return Forbid();
        return Ok(await service.ListarPropias(org, ctx, User.RequiredUserId(), request.Pagina, ct, request.TamanoPagina, request.Id, request.Busqueda));
    }
}
