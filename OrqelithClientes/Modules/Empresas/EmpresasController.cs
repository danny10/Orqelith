using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithClientes.Modules.Empresas.Dto;
using OrqelithClientes.Modules.Empresas.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;

namespace OrqelithClientes.Modules.Empresas.Controllers;

[ApiController]
[Route("api/empresas")]
[Authorize]
public sealed class EmpresasController : ControllerBase
{
    private readonly IEmpresaService _service;
    public EmpresasController(IEmpresaService service) => _service = service;

    [HttpPost]
    [OrqelithCommon.Realtime.NotifyTenantChange("empresa", "created")]
    [Authorize(Policy = Permissions.ClientesWrite)]
    public async Task<ActionResult<ApiResponseDto<EmpresaResponseDto>>> Create([FromBody] CrearEmpresaDto dto)
    {
        var empresa = await _service.CreateAsync(dto, User.RequiredUserId());
        return CreatedAtAction(nameof(GetById), new
        {
            id = empresa.Id
        },
            ApiResponseDto<EmpresaResponseDto>.Ok(empresa, "Empresa creada"));
    }

    [HttpPost("listar")]
    [Authorize(Policy = Permissions.ClientesRead)]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<EmpresaResponseDto>>>> List(
        [FromBody] EmpresasListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<PagedResponseDto<EmpresaResponseDto>>.Ok(await _service.PageAsync(
            request, User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead), cancellationToken)));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.ClientesRead)]
    public async Task<ActionResult<ApiResponseDto<EmpresaResponseDto>>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<EmpresaResponseDto>.Ok(await _service.GetByIdAsync(id, User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead), cancellationToken)));

    [HttpPut("{id:guid}")]
    [OrqelithCommon.Realtime.NotifyTenantChange("empresa", "updated", "id")]
    [Authorize(Policy = Permissions.ClientesWrite)]
    public async Task<ActionResult<ApiResponseDto<EmpresaResponseDto>>> Update(Guid id, [FromBody] ActualizarEmpresaDto dto) =>
        Ok(ApiResponseDto<EmpresaResponseDto>.Ok(await _service.UpdateAsync(id, dto, User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead)), "Empresa actualizada"));
}
