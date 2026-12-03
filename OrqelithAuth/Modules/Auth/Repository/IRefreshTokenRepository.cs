using System.Threading;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithCommon.Dto;
using OrqelithAuth.Modules.Auth.Entities;

namespace OrqelithAuth.Modules.Auth.Repository;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> FindByHashAsync(string hash);
    Task<RefreshToken?> FindActiveSessionAsync(Guid usuarioId, Guid sesionId);
    Task<bool> TouchSessionAsync(Guid usuarioId, Guid sesionId);
    Task AddAsync(RefreshToken token);
    Task<bool> TryRotateAsync(Guid tokenId, RefreshToken replacement);
    Task<bool> IsSessionActiveAsync(Guid usuarioId, Guid sesionId, CancellationToken ct = default);
    Task<IReadOnlyList<SesionDto>> GetSessionsAsync(Guid usuarioId, SesionesListRequestDto request, System.Threading.CancellationToken ct);
    Task<PagedResponseDto<SesionDto>> PageSessionsAsync(Guid usuarioId, SesionesListRequestDto request, System.Threading.CancellationToken ct = default);
    Task<int> RevokeSessionAsync(Guid usuarioId, Guid sesionId);
    Task<int> RevokeAllSessionsAsync(Guid usuarioId);
    Task SaveChangesAsync();
}
