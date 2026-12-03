using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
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
        return StatusCode(StatusCodes.Status201Created, ApiResponseDto<CobroResponseDto>.Ok(result, "Cobro registrado"));
    }

    [HttpPost("buscar")]
    [Authorize(Policy = Permissions.CobrosRead)]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<CobroResponseDto>>>> Get(
        [FromBody] CobrosListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<IReadOnlyList<CobroResponseDto>>.Ok(await _service.GetAsync(
            request, User.RequiredUserId(), User.HasAdministrativeRole(), cancellationToken)));

    [HttpPost("listar")]
    [Authorize(Policy = Permissions.CobrosRead)]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<CobroResponseDto>>>> List(
        [FromBody] CobrosListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<PagedResponseDto<CobroResponseDto>>.Ok(await _service.PageAsync(
            request, User.RequiredUserId(), User.HasAdministrativeRole(), cancellationToken)));

    [HttpPatch("{id:guid}")]
    [OrqelithCommon.Realtime.NotifyTenantChange("cobro", "updated", "id")]
    [Authorize(Policy = Permissions.CobrosUpdate)]
    public async Task<ActionResult<ApiResponseDto<CobroResponseDto>>> Update(Guid id, [FromBody] UpdateCobroDto dto) =>
        Ok(ApiResponseDto<CobroResponseDto>.Ok(await _service.UpdateAsync(id, dto, User.RequiredUserId(), User.HasAdministrativeRole()), "Cobro actualizado"));
}
