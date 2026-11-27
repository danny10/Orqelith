using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Estructura.Dto;
using OrqelithAuth.Modules.Estructura.Services;
using BusinessRoles = global::OrqelithCommon.Constants.Roles;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Estructura;

[ApiController]
[Route("api/estructura/sucursales/propias")]
[Authorize(Roles = BusinessRoles.Operador + "," + BusinessRoles.Consulta)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class SucursalesPropiasController(AsignacionSucursalService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SucursalesPropiasDto>> Listar([FromQuery] int pagina = 1, CancellationToken ct = default, [FromQuery] int tamanoPagina = 25)
    {
        if (!Guid.TryParse(User.FindFirst("org_id")?.Value, out var org) || org == Guid.Empty ||
            !Guid.TryParse(User.FindFirst("ctx")?.Value, out var ctx) || ctx == Guid.Empty ||
            PasswordChangeRestriction.IsRequired(User))
            return Forbid();
        return Ok(await service.ListarPropias(org, ctx, User.RequiredUserId(), pagina, ct, tamanoPagina));
    }
}
