using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Roles.Dto;
using OrqelithAuth.Modules.Roles.Services;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Roles.Controllers;

[ApiController]
[Route("api/roles")]
[Authorize(Policy = OrqelithCommon.Security.Permissions.UsuariosManage)]
public sealed class RolesController : ControllerBase
{
    private readonly IRolService _service;
    public RolesController(IRolService service) => _service = service;

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<PagedResponseDto<RolDto>>>> Get(
        [FromBody] RolesListRequestDto request) =>
        Ok(ApiResponseDto<PagedResponseDto<RolDto>>.Ok(await _service.PageAsync(request)));
}
