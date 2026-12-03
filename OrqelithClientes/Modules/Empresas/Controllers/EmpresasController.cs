using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;

namespace OrqelithClientes.Modules.Empresas.Controllers;

[ApiController]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/empresas")]
public sealed class EmpresasController : ControllerBase
{
    private readonly IEmpresaService _service;
    public EmpresasController(IEmpresaService service) => _service = service;

    [HttpPost]
    [OrqelithCommon.Realtime.NotifyTenantChange("empresa", "created")]
    [Authorize(Policy = Permissions.ClientesWrite)]
    public async Task<ActionResult<ApiResponseDto<EmpresaResponseDto>>> Create([FromBody] CrearEmpresaDto dto)
    {
        var result = await _service.CreateAsync(dto, User.RequiredUserId());
        return StatusCode(StatusCodes.Status201Created,
            ApiResponseDto<EmpresaResponseDto>.Ok(result, "Empresa creada"));
    }

    [HttpPost("buscar")]
    [Authorize(Policy = Permissions.ClientesRead)]
    public async Task<ActionResult<ApiResponseDto<IReadOnlyList<EmpresaResponseDto>>>> Get(
        [FromBody] EmpresasListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<IReadOnlyList<EmpresaResponseDto>>.Ok(await _service.GetAsync(request,
            User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead), cancellationToken)));

    [HttpPost("listar")]
    [Authorize(Policy = Permissions.ClientesRead)]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<EmpresaResponseDto>>>> List(
        [FromBody] EmpresasListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<PagedResponseDto<EmpresaResponseDto>>.Ok(await _service.PageAsync(request,
            User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead), cancellationToken)));

    [HttpPatch("{id:guid}")]
    [OrqelithCommon.Realtime.NotifyTenantChange("empresa", "updated", "id")]
    [Authorize(Policy = Permissions.ClientesWrite)]
    public async Task<ActionResult<ApiResponseDto<EmpresaResponseDto>>> Update(Guid id, [FromBody] ActualizarEmpresaDto dto) =>
        Ok(ApiResponseDto<EmpresaResponseDto>.Ok(await _service.UpdateAsync(id, dto, User.RequiredUserId(),
            User.HasPermission(Permissions.ClientesRead)), "Empresa actualizada"));
}
