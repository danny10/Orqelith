using OrqelithCommon.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Modules.Roles.Dto;
using OrqelithCommon.Dto;

namespace OrqelithAuth.Modules.Roles.Repository;

public sealed class RolRepository(RoleManager<IdentityRole<Guid>> roles)
{
    private IOrderedQueryable<IdentityRole<Guid>> Ordered(RolesListRequestDto request)
    {
        var (_, asc) = ListRules.ValidateSort(request, "nombre", "nombre");
        var nombre = ListRules.Text(request.Nombre, 80);
        var query = roles.Roles.AsNoTracking().AsQueryable();
        if (request.Id.HasValue)
            query = query.Where(x => x.Id == request.Id.Value);
        if (nombre is not null)
            query = query.Where(x => x.Name != null && x.Name.Contains(nombre));
        var ordered = asc ? query.OrderBy(x => x.Name) : query.OrderByDescending(x => x.Name);
        return ordered.ThenBy(x => x.Id);
    }

    public async Task<IReadOnlyList<RolDto>> GetAsync(RolesListRequestDto request, System.Threading.CancellationToken ct) =>
        await Ordered(request).Take(PageBounds.MaximumSize).Select(x => new RolDto(x.Name ?? string.Empty)).ToListAsync(ct);

    public async Task<PagedResponseDto<RolDto>> PageAsync(RolesListRequestDto request, System.Threading.CancellationToken ct = default)
    {
        PageBounds.Validate(request.Pagina, request.TamanoPagina);
        var query = Ordered(request);
        var window = OrderedQueryPage.SelectPage(query, request.Pagina, request.TamanoPagina);
        var total = await query.CountAsync(ct);
        var items = await window.Select(x => new RolDto(x.Name ?? string.Empty)).ToListAsync(ct);
        return PagedResponseDto<RolDto>.Create(request.Pagina, request.TamanoPagina, total, items);
    }
}
