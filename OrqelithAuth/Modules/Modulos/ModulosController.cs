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
public sealed class ModulosController(IAuthorizationService authorization, IModuleConfiguration configuration) : ControllerBase
{
    private bool TryContext(out Guid organization, out Guid context)
    {
        var hasOrganization = Guid.TryParse(User.FindFirst("org_id")?.Value, out organization);
        var hasContext = Guid.TryParse(User.FindFirst("ctx")?.Value, out context);
        return !PasswordChangeRestriction.IsRequired(User) && hasOrganization && organization != Guid.Empty && hasContext && context != Guid.Empty;
    }

    [HttpGet("actual")]
    public async Task<ActionResult<ModulosContextoDto>> Actual(CancellationToken ct = default)
    {
        if (!TryContext(out var organization, out var context))
            return Forbid();
        var canSeeRoadmap = await Allowed(Permissions.UsuariosManage);
        var canConfigure = canSeeRoadmap && IsAdministrator();
        var states = await configuration.ReadAsync(organization, ct);
        var modules = new List<ModuloCatalogoDto>();
        foreach (var module in ModuleCatalog.All)
        {
            var configurable = BusinessModules.SupportsAdmission(module.Code);
            var state = states.TryGetValue(module.Code, out var saved) && configurable ? saved : ModuleAdmissionState.Default;
            var actions = new List<AccionModuloDto>();
            var read = false;
            var write = false;
            foreach (var action in module.Actions)
            {
                var allowed = ((module.Code != "estructura-empresarial" && action.Code != "configurar") || IsAdministrator()) && await Allowed(action.Policy);
                actions.Add(new AccionModuloDto(action.Code, action.Name, allowed,
                    allowed && (!action.RequiresAdmission || state.AdmiteAltas)));
                if (allowed && action.IsWrite)
                    write = true;
                if (allowed && !action.IsWrite)
                    read = true;
            }
            if (!canSeeRoadmap && !read && !write)
                continue;
            modules.Add(new ModuloCatalogoDto(module.Code, module.Domain, module.Name, module.Description,
                module.BackendAvailable ? "backend_disponible" : "planificado", read, write, configurable,
                module.BackendAvailable && state.AdmiteAltas, canConfigure && configurable ? state.Version : null, module.Dependencies, actions.AsReadOnly()));
        }
        return Ok(new ModulosContextoDto(organization, context, canSeeRoadmap, modules.AsReadOnly(), canConfigure));
    }

    [HttpPut("{code}/admision")]
    [Authorize(Policy = Permissions.UsuariosManage)]
    public async Task<IActionResult> SetAdmission(string code, CambiarAdmisionDto dto, CancellationToken ct)
    {
        if (!TryContext(out var organization, out var context) || !IsAdministrator() || !await Allowed(Permissions.UsuariosManage) ||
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
        var policy = code switch
        {
            BusinessModules.Clientes => Permissions.ClientesWrite,
            BusinessModules.Cobros => Permissions.CobrosCreate,
            BusinessModules.Flujos => Permissions.FlujosSolicitar,
            _ => null
        };
        if (policy is null)
            return NotFound();
        if (!await Allowed(policy))
            return Forbid();
        var states = await configuration.ReadAsync(organization, ct);
        return states.TryGetValue(code, out var state) && !state.AdmiteAltas
            ? Conflict(new ProblemDetails
            {
                Status = 409,
                Title = "Nuevas altas pausadas"
            }) : NoContent();
    }

    private bool IsAdministrator() => User.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorEmpresa) || User.IsInRole(global::OrqelithCommon.Constants.Roles.AdministradorGlobal);
    private async Task<bool> Allowed(string? policy) => policy is not null &&
        (await authorization.AuthorizeAsync(User, null, policy)).Succeeded;
}
