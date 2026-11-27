using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithCommon.Security;
using CompanyRoles = OrqelithCommon.Constants.Roles;
namespace OrqelithAuth.Modules.Users.Controllers;

[ApiController]
[Route("api/usuarios/gestion")]
[Authorize(Policy = Permissions.UsuariosManage, Roles = CompanyRoles.AdministradorGlobal + "," + CompanyRoles.AdministradorEmpresa)]
public sealed class GestionUsuariosController(OrganizacionesService service) : ControllerBase
{
    [HttpPost("listar")] public async Task<IActionResult> List(GestionUsuariosListDto dto, CancellationToken ct) => Ok(await service.UserList(dto, User, ct));
    [HttpPost("destinos")] public async Task<IActionResult> Destinations(DestinosListDto dto, CancellationToken ct) => Ok(await service.Destinations(dto, User, ct));
    [HttpPost("membresias/lote")] public async Task<IActionResult> Batch(LoteMembresiasDto dto, CancellationToken ct) => Ok(await service.ApplyBatch(dto, User, HttpContext.TraceIdentifier, ct));
    [HttpPut("{org:guid}/{id:guid}")]
    public async Task<IActionResult> Edit(Guid org, Guid id, EditarCuentaDto dto, CancellationToken ct)
    {
        await service.EditAccount(org, id, dto, User, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }
    [HttpPut("{org:guid}/{id:guid}/membresia")]
    public async Task<IActionResult> EditAccess(Guid org, Guid id, EditarAccesoDto dto, CancellationToken ct)
    {
        await service.EditAccess(org, id, dto, User, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }
    [HttpPost("cuentas/estado")][Authorize(Roles = CompanyRoles.AdministradorGlobal)] public async Task<IActionResult> State(EstadoCuentasDto dto, CancellationToken ct) => Ok(await service.AccountState(dto, User, HttpContext.TraceIdentifier, ct));
}
