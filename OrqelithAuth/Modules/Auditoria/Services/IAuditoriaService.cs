using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithCommon.Dto;
using System.Collections.Generic;
using OrqelithAuth.Modules.Personal.Dto;
using OrqelithAuth.Modules.Auditoria.Dto;

namespace OrqelithAuth.Modules.Auditoria.Services;

public interface IAuditoriaService
{
    Task<PagedResponseDto<AuditoriaItemDto>> List(Guid? org, AuditoriaListRequestDto request, ClaimsPrincipal actor, CancellationToken ct);
}
