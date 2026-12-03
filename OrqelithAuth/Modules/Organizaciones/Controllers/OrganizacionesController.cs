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
namespace OrqelithAuth.Modules.Organizaciones.Controllers;

[ApiController]
[Route("api/organizaciones")]
[Authorize]
public sealed class OrganizacionesController : ControllerBase
{
    private readonly IOrganizacionesService _service;
    public OrganizacionesController(IOrganizacionesService service)
    {
        _service = service;
    }
    [HttpPost("mias/buscar")]
    public async Task<IActionResult> SearchOwn([FromBody] MisOrganizacionesListRequestDto request, CancellationToken ct) =>
        Ok(await _service.GetOwnAsync(request, User, ct));
    [HttpPost("mias")]
    [ProducesResponseType(typeof(PagedResponseDto<MisOrganizacionesItemDto>), 200)]
    public async Task<IActionResult> Mias([FromBody] MisOrganizacionesListRequestDto request, CancellationToken ct) =>
        Ok(await _service.Mias(request, User, ct));
    [HttpPost("buscar")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    public async Task<IActionResult> Search([FromBody] OrganizacionesListRequestDto request, CancellationToken ct) =>
        Ok(await _service.GetAsync(request, User, ct));

    [HttpPost("listar")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    [ProducesResponseType(typeof(OrganizacionPaginaDto), 200)]
    public async Task<IActionResult> Todas([FromBody] OrganizacionesListRequestDto request, CancellationToken ct) =>
        Ok(await _service.List(request, User, ct));

    [HttpPost]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    [ProducesResponseType(typeof(AltaOrganizacionResultadoDto), 201)]
    public async Task<IActionResult> Crear(AltaOrganizacionDto dto, CancellationToken ct) =>
        StatusCode(201, await _service.Create(dto, User, HttpContext.TraceIdentifier, ct));

    [HttpGet("{orgId:guid}")]
    [ProducesResponseType(typeof(OrganizacionDetalleDto), 200)]
    public async Task<IActionResult> Detail(Guid orgId, CancellationToken ct) => Ok(await _service.Detail(orgId, User, ct));

    [HttpGet("actual")]
    [ProducesResponseType(typeof(OrganizacionDetalleDto), 200)]
    public async Task<IActionResult> Actual(CancellationToken ct) =>
        Guid.TryParse(User.FindFirst("org_id")?.Value, out var org) ? Ok(await _service.Detail(org, User, ct)) : BadRequest(new
        {
            detail = "Selecciona una organización."
        });

    [HttpPatch("{orgId:guid}")]
    [ProducesResponseType(typeof(OrganizacionDetalleDto), 200)]
    public async Task<IActionResult> Update(Guid orgId, ActualizarOrganizacionDto dto, CancellationToken ct) =>
        Ok(await _service.Update(orgId, dto, User, HttpContext.TraceIdentifier, ct));

    [HttpPatch("{orgId:guid}/estado")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    [ProducesResponseType(typeof(OrganizacionEstadoResultadoDto), 200)]
    public async Task<IActionResult> State(Guid orgId, EstadoOrganizacionDto dto, CancellationToken ct) =>
        Ok(await _service.State(orgId, dto, User, HttpContext.TraceIdentifier, ct));

    [HttpPost("estado/impacto")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    [ProducesResponseType(typeof(ImpactoOrganizacionesDto), 200)]
    public async Task<IActionResult> StateImpact(LoteOrganizacionesDto dto, CancellationToken ct) => Ok(await _service.PreviewState(dto, User, ct));

    [HttpPost("estado/lote")]
    [Authorize(Policy = Permissions.OrganizacionesManage)]
    [ProducesResponseType(typeof(LoteOrganizacionesResultadoDto), 200)]
    public async Task<IActionResult> StateBatch(LoteOrganizacionesDto dto, CancellationToken ct) => Ok(await _service.BatchState(dto, User, HttpContext.TraceIdentifier, ct));

}
