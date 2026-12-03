using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Organizaciones.Dto;
using OrqelithAuth.Modules.Users.Dto;
using OrqelithCommon.Dto;
using System.Collections.Generic;
using OrqelithAuth.Modules.Personal.Dto;

namespace OrqelithAuth.Modules.Personal.Services;

public interface ICuentasPersonalesService
{
    Task<PagedResponseDto<CuentaPersonalItem>> PersonalAccounts(PersonalAccountsListDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<IReadOnlyList<CuentaPersonalItem>> GetAsync(PersonalAccountsListDto request, ClaimsPrincipal actor, CancellationToken ct);
    Task<CuentaPersonalItem> CreatePersonalAccount(AltaCuentaPersonalDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
    Task<CuentaPersonalItem> ChangePersonalAccount(Guid id, EstadoCuentaPersonalDto dto, ClaimsPrincipal actor, string trace, CancellationToken ct);
}
