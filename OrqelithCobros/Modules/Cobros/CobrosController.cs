using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCobros.Modules.Cobros.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;

namespace OrqelithCobros.Modules.Cobros.Controllers;

[ApiController]
[Route("api/cobros")]
[Authorize]
public sealed class CobrosController : ControllerBase
{
    private readonly ICobroService _service;
    public CobrosController(ICobroService service) => _service = service;

    [HttpPost]
    [OrqelithCommon.Realtime.NotifyTenantChange("cobro", "created")]
    [Authorize(Policy = Permissions.CobrosCreate)]
    public async Task<ActionResult<ApiResponseDto<CobroResponseDto>>> Create(
        [FromBody] CreateCobroDto dto, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
    {
        var result = await _service.CreateAsync(dto, User.RequiredUserId(), idempotencyKey ?? string.Empty);
        return CreatedAtAction(nameof(GetById), new
        {
            id = result.Id
        }, ApiResponseDto<CobroResponseDto>.Ok(result, "Cobro registrado"));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.CobrosRead)]
    public async Task<ActionResult<ApiResponseDto<CobroResponseDto>>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<CobroResponseDto>.Ok(await _service.GetByIdAsync(id, User.RequiredUserId(), (User.IsInRole(Roles.AdministradorEmpresa) || User.IsInRole(Roles.AdministradorGlobal)), cancellationToken)));

    [HttpPost("listar")]
    [Authorize(Policy = Permissions.CobrosRead)]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<CobroResponseDto>>>> GetByPersona(
        [FromBody] CobrosListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<PagedResponseDto<CobroResponseDto>>.Ok(await _service.PageByPersonaAsync(
            request, User.RequiredUserId(),
            (User.IsInRole(Roles.AdministradorEmpresa) || User.IsInRole(Roles.AdministradorGlobal)), cancellationToken)));

    [HttpPut("{id:guid}")]
    [OrqelithCommon.Realtime.NotifyTenantChange("cobro", "updated", "id")]
    [Authorize(Policy = Permissions.CobrosUpdate)]
    public async Task<ActionResult<ApiResponseDto<CobroResponseDto>>> Update(Guid id, [FromBody] UpdateCobroDto dto) =>
        Ok(ApiResponseDto<CobroResponseDto>.Ok(await _service.UpdateAsync(id, dto, User.RequiredUserId(), (User.IsInRole(Roles.AdministradorEmpresa) || User.IsInRole(Roles.AdministradorGlobal))), "Cobro actualizado"));
}
