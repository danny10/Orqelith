using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Modulos.Dto;
using OrqelithAuth.Modules.Modulos.Services;
using OrqelithCommon.Security;

namespace OrqelithAuth.Modules.Modulos;

[ApiController]
[Route("api/modulos")]
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ModulosController(IAuthorizationService authorization, IModuleConfiguration configuration, IModuleCatalogService catalog) : ControllerBase
{
    private bool TryContext(out Guid organization, out Guid context) => User.TryBusinessContext(out organization, out context);

    [HttpGet("actual")]
    public async Task<ActionResult<ModulosContextoDto>> Actual(CancellationToken ct = default)
    {
        if (!TryContext(out var organization, out var context))
            return Forbid();
        return Ok(await catalog.ActualAsync(organization, context, User, ct));
    }

    [HttpPatch("{code}/admision")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    [ProducesResponseType(204)]
    public async Task<IActionResult> SetAdmission(string code, CambiarAdmisionDto dto, CancellationToken ct)
    {
        if (!TryContext(out var organization, out var context) || !User.HasAdministrativeRole() || !await Allowed(Permissions.UsuariosManage) ||
            dto.OrganizacionId != organization || dto.ContextoId != context)
            return Forbid();
        await configuration.SetAsync(organization, User.RequiredUserId(), code, dto, HttpContext.TraceIdentifier, ct);
        return NoContent();
    }

    // Internal server-to-server admission using the same user's validated JWT; no extra privilege.
    [HttpGet("admision/{code}")]
    public async Task<IActionResult> Admission(string code, CancellationToken ct)
    {
        if (!TryContext(out var organization, out _))
            return Forbid();
        var policy = ModuleCatalog.AdmissionPolicy(code);
        if (policy is null)
            return NotFound();
        if (!await Allowed(policy))
            return Forbid();
        var states = await configuration.ReadAsync(organization, ct, code);
        return states.TryGetValue(code, out var state) && !state.AdmiteAltas
            ? Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Nuevas altas pausadas"
            }) : NoContent();
    }

    private async Task<bool> Allowed(string? policy) => policy is not null &&
        (await authorization.AuthorizeAsync(User, null, policy)).Succeeded;
}
