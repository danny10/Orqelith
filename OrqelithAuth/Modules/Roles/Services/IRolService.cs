using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Roles.Dto;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Roles.Services;

public interface IRolService
{
    Task<IReadOnlyList<RolDto>> GetAsync(RolesListRequestDto request, System.Threading.CancellationToken ct);
    Task<PagedResponseDto<RolDto>> PageAsync(RolesListRequestDto request, System.Threading.CancellationToken ct = default);
}
