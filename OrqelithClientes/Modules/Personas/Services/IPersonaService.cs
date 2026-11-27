using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Services;

public interface IPersonaService
{
    Task<PersonaResponseDto> CreateAsync(CreatePersonaDto dto, Guid propietarioUsuarioId);
    Task<PersonaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PersonaResponseDto>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto, Guid propietarioUsuarioId);

    Task<PersonaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PersonaResponseDto>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto, Guid propietarioUsuarioId, bool esAdministrador);
    Task<OrqelithCommon.Dto.PagedResponseDto<PersonaResponseDto>> PageAsync(PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
}
