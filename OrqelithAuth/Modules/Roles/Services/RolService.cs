using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Roles.Dto;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Roles.Services;

public sealed class RolService : IRolService
{
    private readonly RoleManager<IdentityRole<Guid>> _roles;
    public RolService(RoleManager<IdentityRole<Guid>> roles) => _roles = roles;
    public async Task<IReadOnlyList<RolDto>> ListarAsync() =>
        await _roles.Roles.OrderBy(x => x.Name).Select(x => new RolDto(x.Name ?? string.Empty)).ToListAsync();

    public async Task<PagedResponseDto<RolDto>> PageAsync(RolesListRequestDto request)
    {
        var (_, asc) = ListRules.Validate(request, "nombre", "nombre");
        var nombre = ListRules.Text(request.Nombre, 80);
        var query = _roles.Roles.AsNoTracking().AsQueryable();
        if (nombre is not null)
            query = query.Where(x => x.Name != null && x.Name.Contains(nombre));
        var total = await query.CountAsync();
        var ordered = asc ? query.OrderBy(x => x.Name) : query.OrderByDescending(x => x.Name);
        var items = await ordered.ThenBy(x => x.Id).Skip((request.Pagina - 1) * request.TamanoPagina)
            .Take(request.TamanoPagina).Select(x => new RolDto(x.Name ?? string.Empty)).ToListAsync();
        return PagedResponseDto<RolDto>.Create(request.Pagina, request.TamanoPagina, total, items);
    }
}
