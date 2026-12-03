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
using OrqelithAuth.Modules.Auditoria.Services;
using CompanyRoles = OrqelithCommon.Constants.Roles;

namespace OrqelithAuth.Modules.Auditoria.Controllers;

[ApiController]
[Route("api/organizaciones")]
[Authorize]
public sealed class AuditoriaController(IAuditoriaService service) : ControllerBase
{
    [HttpPost("auditoria/listar")]
    [Authorize(Policy = Permissions.AuditoriaRead, Roles = CompanyRoles.AdministradorGlobal)]
    [ProducesResponseType(typeof(PagedResponseDto<AuditoriaItemDto>), 200)]
    public async Task<IActionResult> AuditoriaGlobal([FromBody] AuditoriaListRequestDto request, CancellationToken ct) => Ok(await service.List(request.OrganizacionId, request, User, ct));

}
