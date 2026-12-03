using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Roles.Dto;
using OrqelithCommon.Dto;

using OrqelithAuth.Modules.Roles.Repository;
namespace OrqelithAuth.Modules.Roles.Services;

public sealed class RolService(RolRepository repository) : IRolService
{
    public Task<IReadOnlyList<RolDto>> GetAsync(RolesListRequestDto request, System.Threading.CancellationToken ct) => repository.GetAsync(request, ct);
    public Task<PagedResponseDto<RolDto>> PageAsync(RolesListRequestDto request, System.Threading.CancellationToken ct = default) => repository.PageAsync(request, ct);
}
