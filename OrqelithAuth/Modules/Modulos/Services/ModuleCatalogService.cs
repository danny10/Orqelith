using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrqelithAuth.Modules.Modulos.Dto;
using OrqelithAuth.Modules.Modulos.Services;
using OrqelithCommon.Security;

using System.Security.Claims;
namespace OrqelithAuth.Modules.Modulos.Services;

public sealed class ModuleCatalogService(IAuthorizationService authorization, IModuleConfiguration configuration) : IModuleCatalogService
{
    public async Task<ModulosContextoDto> ActualAsync(Guid organization, Guid context, ClaimsPrincipal actor, CancellationToken ct)
    {
        var canSeeRoadmap = await Allowed(actor, Permissions.UsuariosManage);
        var canConfigure = canSeeRoadmap && actor.HasAdministrativeRole();
        var states = await configuration.ReadAsync(organization, ct);
        var modules = new List<ModuloCatalogoDto>();
        foreach (var module in ModuleCatalog.All)
        {
            var configurable = module.SupportsAdmission;
            var state = states.TryGetValue(module.Code, out var saved) && configurable ? saved : ModuleAdmissionState.Default;
            var actions = new List<AccionModuloDto>();
            var read = false;
            var write = false;
            foreach (var action in module.Actions)
            {
                var allowed = ((module.Code != "estructura-empresarial" && action.Code != "configurar") || actor.HasAdministrativeRole()) && await Allowed(actor, action.Policy);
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
        return new ModulosContextoDto(organization, context, canSeeRoadmap, modules.AsReadOnly(), canConfigure);
    }

    private async Task<bool> Allowed(ClaimsPrincipal actor, string? policy) => policy is not null && (await authorization.AuthorizeAsync(actor, null, policy)).Succeeded;
}
