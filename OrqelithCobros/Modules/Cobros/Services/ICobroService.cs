using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Dto;

namespace OrqelithCobros.Modules.Cobros.Services;

public interface ICobroService
{
    Task<CobroResponseDto> CreateAsync(CreateCobroDto dto, Guid usuarioId, string idempotencyKey);
    Task<CobroResponseDto> GetByIdAsync(Guid id, Guid usuarioId);
    Task<IReadOnlyList<CobroResponseDto>> GetByPersonaAsync(Guid personaId, Guid usuarioId);
    Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto, Guid usuarioId);

    Task<CobroResponseDto> GetByIdAsync(Guid id, Guid usuarioId, bool esAdministrador);
    Task<IReadOnlyList<CobroResponseDto>> GetByPersonaAsync(Guid personaId, Guid usuarioId, bool esAdministrador);
    Task<CobroResponseDto> UpdateAsync(Guid id, UpdateCobroDto dto, Guid usuarioId, bool esAdministrador);
    Task<OrqelithCommon.Dto.PagedResponseDto<CobroResponseDto>> PageByPersonaAsync(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador);
}
