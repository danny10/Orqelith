using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;

namespace OrqelithClientes.Modules.Personas.Controllers;

[ApiController]
[Authorize]
[Route("api/personas")]
public sealed class PersonasController : ControllerBase
{
    private readonly IPersonaService _service;
    public PersonasController(IPersonaService service) => _service = service;

    [HttpPost]
    [OrqelithCommon.Realtime.NotifyTenantChange("persona", "created")]
    [Authorize(Policy = Permissions.ClientesWrite)]
    public async Task<ActionResult<ApiResponseDto<PersonaResponseDto>>> Create([FromBody] CreatePersonaDto dto)
    {
        var result = await _service.CreateAsync(dto, User.RequiredUserId());
        return CreatedAtAction(nameof(GetById), new
        {
            id = result.Id
        }, ApiResponseDto<PersonaResponseDto>.Ok(result, "Persona creada"));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.ClientesRead)]
    public async Task<ActionResult<ApiResponseDto<PersonaResponseDto>>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<PersonaResponseDto>.Ok(await _service.GetByIdAsync(id, User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead), cancellationToken)));

    [HttpPost("listar")]
    [Authorize(Policy = Permissions.ClientesRead)]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<PersonaResponseDto>>>> List(
        [FromBody] PersonasListRequestDto request, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<PagedResponseDto<PersonaResponseDto>>.Ok(await _service.PageAsync(
            request, User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead), cancellationToken)));

    [HttpPut("{id:guid}")]
    [OrqelithCommon.Realtime.NotifyTenantChange("persona", "updated", "id")]
    [Authorize(Policy = Permissions.ClientesWrite)]
    public async Task<ActionResult<ApiResponseDto<PersonaResponseDto>>> Update(Guid id, [FromBody] UpdatePersonaDto dto) =>
        Ok(ApiResponseDto<PersonaResponseDto>.Ok(await _service.UpdateAsync(id, dto, User.RequiredUserId(), User.HasPermission(Permissions.ClientesRead)), "Persona actualizada"));
}
