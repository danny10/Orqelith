using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithCommon.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Services;

public interface IPersonaService
{
    Task<PersonaResponseDto> CreateAsync(CreatePersonaDto dto, Guid propietarioUsuarioId);
    Task<IReadOnlyList<PersonaResponseDto>> GetAsync(PersonasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, CancellationToken cancellationToken = default);
    Task<PagedResponseDto<PersonaResponseDto>> PageAsync(PersonasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, CancellationToken cancellationToken = default);
    Task<PersonaSummaryDto> GetChargeReferenceAsync(Guid id, Guid actorId, CancellationToken cancellationToken = default);
    Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto, Guid propietarioUsuarioId, bool esAdministrador);
}
