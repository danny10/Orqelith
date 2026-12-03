using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithCommon.Dto;
using System.Collections.Generic;
using OrqelithAuth.Modules.Personal.Dto;

namespace OrqelithAuth.Modules.Membresias.Services;

public interface IMembresiasService
{
    Task<PagedResponseDto<MiembroItem>> Members(Guid org, MiembrosListRequestDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<IReadOnlyList<MiembroItem>> GetAsync(Guid org, MiembrosListRequestDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<AltaMiembroResultadoDto> AddMember(Guid org, AltaMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task ChangeMember(Guid org, Guid userId, CambiarMiembroDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task<InvitacionResultadoDto> ResendInvite(Guid org, Guid userId, ClaimsPrincipal actor, string trace, CancellationToken ct);
}
