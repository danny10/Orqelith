using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Personal.Dto;
using OrqelithAuth.Modules.Personal.Services;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Personal;

[ApiController]
[Route("api/personal/espacio")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class EspacioPersonalController(IEspacioPersonalService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MiEspacioDto>> Consultar(CancellationToken ct)
    {
        if (PasswordChangeRestriction.IsRequired(User))
            return Forbid();
        return Ok(await service.Consultar(User.RequiredUserId(), ct));
    }

    [HttpPost]
    [ProducesResponseType(typeof(MiEspacioDto), 201)]
    public async Task<ActionResult<MiEspacioDto>> Crear(CrearEspacioDto dto, CancellationToken ct)
    {
        if (PasswordChangeRestriction.IsRequired(User))
            return Forbid();
        return StatusCode(201, await service.Crear(User.RequiredUserId(), dto, ct));
    }

    [HttpPatch]
    public async Task<ActionResult<MiEspacioDto>> Actualizar(ActualizarEspacioDto dto, CancellationToken ct)
    {
        if (PasswordChangeRestriction.IsRequired(User))
            return Forbid();
        return Ok(await service.Actualizar(User.RequiredUserId(), dto, ct));
    }
}
