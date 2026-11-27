using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Dto;

namespace OrqelithCobros.Modules.Cobros.Services;

public interface ICobroService
{
    Task<CobroResponseDto> CreateAsync(CreateCobroDto dto, Guid usuarioId, string idempotencyKey);
    Task<CobroResponseDto> GetByIdAsync(Guid id, Guid usuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CobroResponseDto>> GetByPersonaAsync(Guid personaId, Guid usuarioId, CancellationToken cancellationToken = default);
    Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto, Guid usuarioId);

    Task<CobroResponseDto> GetByIdAsync(Guid id, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CobroResponseDto>> GetByPersonaAsync(Guid personaId, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto, Guid usuarioId, bool esAdministrador);
    Task<OrqelithCommon.Dto.PagedResponseDto<CobroResponseDto>> PageByPersonaAsync(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
}
