using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithCobros.Modules.Conciliacion.Dto;
using OrqelithCobros.Modules.Conciliacion.Services;
using OrqelithCommon.Constants;
using OrqelithCommon.Dto;
using OrqelithCommon.Security;

namespace OrqelithCobros.Modules.Conciliacion;

[ApiController]
[Route("api/cobros/{cobroId:guid}/conciliacion")]
[Authorize(Roles = Roles.AdministradorEmpresa + "," + Roles.AdministradorGlobal)]
[Authorize(Policy = Permissions.CobrosRead)]
[Authorize(Policy = Permissions.PagosRead)]
public sealed class ConciliacionController(ConciliacionService service) : ControllerBase
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<ApiResponseDto<ConciliacionResponseDto>>> Consultar(
        Guid cobroId, CancellationToken cancellationToken) =>
        Ok(ApiResponseDto<ConciliacionResponseDto>.Ok(await service.ConsultarAsync(cobroId, cancellationToken)));
}
