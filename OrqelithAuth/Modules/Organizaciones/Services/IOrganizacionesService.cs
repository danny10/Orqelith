using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithCommon.Dto;
using System.Collections.Generic;
using OrqelithAuth.Modules.Personal.Dto;

namespace OrqelithAuth.Modules.Organizaciones.Services;

public interface IOrganizacionesService
{
    Task AuthorizeAudit(Guid orgId, ClaimsPrincipal actor, CancellationToken ct);
    Task<OrganizacionDetalleDto> Detail(Guid orgId, ClaimsPrincipal actor, CancellationToken ct);
    Task<OrganizacionPaginaDto> List(OrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<IReadOnlyList<OrganizacionItem>> GetAsync(OrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<PagedResponseDto<MisOrganizacionesItemDto>> Mias(MisOrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<IReadOnlyList<MisOrganizacionesItemDto>> GetOwnAsync(MisOrganizacionesListRequestDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<AltaOrganizacionResultadoDto> Create(AltaOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task<OrganizacionDetalleDto> Update(Guid id, ActualizarOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task<OrganizacionEstadoResultadoDto> State(Guid id, EstadoOrganizacionDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task<ImpactoOrganizacionesDto> PreviewState(LoteOrganizacionesDto dto, ClaimsPrincipal actor, CancellationToken ct);
    Task<LoteOrganizacionesResultadoDto> BatchState(LoteOrganizacionesDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
}
