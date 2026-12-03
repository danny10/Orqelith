using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Organizaciones.Services;
using System.Threading;
using OrqelithAuth.Modules.Auditoria.Dto;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Dto;
using OrqelithAuth.Modules.Membresias.Services;
using OrqelithAuth.Modules.Organizaciones.Controllers;
namespace OrqelithAuth.Modules.Membresias.Controllers;

[ApiController]
[Route("api/organizaciones")]
[Authorize]
public sealed class MembresiasController(IMembresiasService _service) : ControllerBase
{
    [HttpPost("{orgId:guid}/usuarios/buscar")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> Search(Guid orgId, MiembrosListRequestDto dto, CancellationToken ct) =>
        Ok(await _service.GetAsync(orgId, dto, User, ct));

    [HttpPost("{orgId:guid}/usuarios/listar")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [ProducesResponseType(typeof(PagedResponseDto<MiembroItem>), 200)]
    public async Task<IActionResult> Members(Guid orgId, MiembrosListRequestDto dto, CancellationToken ct) =>
        Ok(await _service.Members(orgId, dto, User, ct));

    [HttpPost("{orgId:guid}/usuarios")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [ProducesResponseType(typeof(AltaMiembroResultadoDto), 201)]
    public async Task<IActionResult> AddMember(Guid orgId, AltaMiembroDto dto, CancellationToken ct) =>
        StatusCode(201, await _service.AddMember(orgId, dto, User, HttpContext.TraceIdentifier, ct));

    [HttpPatch("{orgId:guid}/usuarios/{usuarioId:guid}")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> ChangeMember(Guid orgId, Guid usuarioId, CambiarMiembroDto dto, CancellationToken ct)
    {
        await _service.ChangeMember(orgId, usuarioId, dto, User, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }

    [HttpPost("{orgId:guid}/usuarios/{usuarioId:guid}/invitacion")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("auth-public")]
    [ProducesResponseType(typeof(InvitacionResultadoDto), 200)]
    public async Task<IActionResult> Resend(Guid orgId, Guid usuarioId, CancellationToken ct) =>
        Ok(await _service.ResendInvite(orgId, usuarioId, User, HttpContext.TraceIdentifier, ct));
}
