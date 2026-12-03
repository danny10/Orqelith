using OrqelithCommon.Dto;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.GestionUsuarios.Services;
using OrqelithCommon.Security;
using CompanyRoles = OrqelithCommon.Constants.Roles;
namespace OrqelithAuth.Modules.Users.Controllers;

[ApiController]
[Route("api/usuarios/gestion")]
[Authorize(Policy = Permissions.UsuariosManage, Roles = CompanyRoles.AdministradorGlobal + "," + CompanyRoles.AdministradorEmpresa)]
public sealed class GestionUsuariosController(IGestionUsuariosService service) : ControllerBase
{
    [HttpPost("buscar")] public async Task<IActionResult> Search(GestionUsuariosListDto dto, CancellationToken ct) => Ok(await service.GetAsync(dto, User, ct));
    [HttpPost("listar")]
    [ProducesResponseType(typeof(PagedResponseDto<GestionUsuarioItem>), 200)]
    public async Task<IActionResult> List(GestionUsuariosListDto dto, CancellationToken ct) => Ok(await service.UserList(dto, User, ct));
    [HttpPost("destinos/buscar")] public async Task<IActionResult> SearchDestinations(DestinosListDto dto, CancellationToken ct) => Ok(await service.SearchDestinations(dto, User, ct));
    [HttpPost("destinos")]
    [ProducesResponseType(typeof(PagedResponseDto<DestinoItem>), 200)]
    public async Task<IActionResult> Destinations(DestinosListDto dto, CancellationToken ct) => Ok(await service.Destinations(dto, User, ct));
    [HttpPost("membresias/lote")]
    [ProducesResponseType(typeof(ResultadoLoteUsuariosDto), 200)]
    public async Task<IActionResult> Batch(LoteMembresiasDto dto, CancellationToken ct) => Ok(await service.ApplyBatch(dto, User, HttpContext.TraceIdentifier, ct));
    [HttpPatch("{org:guid}/{id:guid}")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Edit(Guid org, Guid id, EditarCuentaDto dto, CancellationToken ct)
    {
        await service.EditAccount(org, id, dto, User, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }
    [HttpPatch("{org:guid}/{id:guid}/membresia")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> EditAccess(Guid org, Guid id, EditarAccesoDto dto, CancellationToken ct)
    {
        await service.EditAccess(org, id, dto, User, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }
    [HttpPost("cuentas/estado")]
    [Authorize(Roles = CompanyRoles.AdministradorGlobal)]
    [ProducesResponseType(typeof(ResultadoLoteUsuariosDto), 200)]
    public async Task<IActionResult> State(EstadoCuentasDto dto, CancellationToken ct) => Ok(await service.AccountState(dto, User, HttpContext.TraceIdentifier, ct));
}
