using OrqelithCommon.Dto;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Personal.Services;
using OrqelithAuth.Modules.Personal.Dto;
using OrqelithCommon.Security;
using GlobalRole = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Personal;

[ApiController]
[Route("api/personal/cuentas")]
[Authorize(Roles = GlobalRole.AdministradorGlobal, Policy = Permissions.UsuariosManage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CuentasPersonalesController(ICuentasPersonalesService service) : ControllerBase
{
    [HttpPost("buscar")]
    public async Task<IActionResult> Search([FromBody] PersonalAccountsListDto request, CancellationToken ct) =>
        Ok(await service.GetAsync(request, User, ct));
    [HttpPost("listar")]
    [ProducesResponseType(typeof(PagedResponseDto<CuentaPersonalItem>), 200)]
    public async Task<IActionResult> Listar([FromBody] PersonalAccountsListDto request, CancellationToken ct) =>
        Ok(await service.PersonalAccounts(request, User, ct));
    [HttpPost]
    [ProducesResponseType(typeof(CuentaPersonalItem), 201)]
    public async Task<IActionResult> Crear(AltaCuentaPersonalDto dto, CancellationToken ct) =>
        StatusCode(201, await service.CreatePersonalAccount(dto, User, HttpContext.TraceIdentifier, ct));
    [HttpPatch("{id:guid}/estado")]
    [ProducesResponseType(typeof(CuentaPersonalItem), 200)]
    public async Task<IActionResult> Estado(Guid id, EstadoCuentaPersonalDto dto, CancellationToken ct) =>
        Ok(await service.ChangePersonalAccount(id, dto, User, HttpContext.TraceIdentifier, ct));
}
