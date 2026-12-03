using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithCommon.Dto;
using System.Collections.Generic;
using OrqelithAuth.Modules.Personal.Dto;

namespace OrqelithAuth.Modules.GestionUsuarios.Services;

public interface IGestionUsuariosService
{
    Task<PagedResponseDto<GestionUsuarioItem>> UserList(GestionUsuariosListDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<IReadOnlyList<GestionUsuarioItem>> GetAsync(GestionUsuariosListDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<PagedResponseDto<DestinoItem>> Destinations(DestinosListDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<IReadOnlyList<DestinoItem>> SearchDestinations(DestinosListDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<ResultadoLoteUsuariosDto> ApplyBatch(LoteMembresiasDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task EditAccess(Guid org, Guid id, EditarAccesoDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task EditAccount(Guid org, Guid id, EditarCuentaDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task<ResultadoLoteUsuariosDto> AccountState(EstadoCuentasDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
}
