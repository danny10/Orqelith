using System.Threading;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithCommon.Dto;
using OrqelithAuth.Modules.Users.Dto;

namespace OrqelithAuth.Modules.Auth.Services;

public interface IAuthService
{
    Task<UsuarioDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto, string? trace = null);
    Task<AuthResponseDto> RefreshAsync(RefreshTokenDto dto);
    Task<AuthResponseDto> ChangeContextAsync(Guid userId, Guid sessionId, Guid? orgId, Guid? expectedContext = null, string? refreshProof = null);
    Task<bool> TouchSessionAsync(Guid userId, Guid sessionId);
    Task<bool> ValidateClaimsAsync(Guid userId, Guid sessionId, Guid? orgId,
        IEnumerable<string> roles, IEnumerable<string> permissions, bool hasMfa, DateTimeOffset? mfaTs, Guid? contextId = null, CancellationToken ct = default);
    Task<bool> IsSessionActiveAsync(Guid usuarioId, Guid sesionId, CancellationToken ct = default);
    Task<IReadOnlyList<SesionDto>> GetSessionsAsync(Guid usuarioId, SesionesListRequestDto request, System.Threading.CancellationToken ct);
    Task<PagedResponseDto<SesionDto>> PageSessionsAsync(Guid usuarioId, SesionesListRequestDto request, System.Threading.CancellationToken ct = default);
    Task LogoutSessionAsync(Guid usuarioId, Guid sesionId);
    Task LogoutAllAsync(Guid usuarioId);
}
