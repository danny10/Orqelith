using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Modulos.Dto;
using System.Security.Claims;

namespace OrqelithAuth.Modules.Modulos.Services;

public interface IModuleCatalogService
{
    Task<ModulosContextoDto> ActualAsync(Guid organization, Guid context, ClaimsPrincipal actor, CancellationToken ct);
}
