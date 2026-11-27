using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Organizaciones.Services;
using OrqelithAuth.Modules.Personal.Dto;
using OrqelithCommon.Security;
using GlobalRole = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Personal;

[ApiController]
[Route("api/personal/cuentas")]
[Authorize(Roles = GlobalRole.AdministradorGlobal, Policy = Permissions.UsuariosManage)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class CuentasPersonalesController(OrganizacionesService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Listar(CancellationToken ct, int pagina = 1, int tamanoPagina = 20, string? busqueda = null) =>
        Ok(await service.PersonalAccounts(pagina, tamanoPagina, busqueda, User, ct));
    [HttpPost]
    public async Task<IActionResult> Crear(AltaCuentaPersonalDto dto, CancellationToken ct) =>
        StatusCode(201, await service.CreatePersonalAccount(dto, User, HttpContext.TraceIdentifier, ct));
    [HttpPut("{id:guid}/estado")]
    public async Task<IActionResult> Estado(Guid id, EstadoCuentaPersonalDto dto, CancellationToken ct) =>
        Ok(await service.ChangePersonalAccount(id, dto, User, HttpContext.TraceIdentifier, ct));
}
