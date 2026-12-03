using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCommon.Dto;

namespace OrqelithCobros.Modules.Cobros.Services;

public interface ICobroService
{
    Task<CobroResponseDto> CreateAsync(CreateCobroDto dto, Guid usuarioId, string idempotencyKey);
    Task<IReadOnlyList<CobroResponseDto>> GetAsync(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<PagedResponseDto<CobroResponseDto>> PageAsync(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto, Guid usuarioId, bool esAdministrador);
}
