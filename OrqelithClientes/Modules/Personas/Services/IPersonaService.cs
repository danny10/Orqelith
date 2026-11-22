using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Services;

public interface IPersonaService
{
    Task<PersonaResponseDto> CreateAsync(CreatePersonaDto dto, Guid propietarioUsuarioId);
    Task<PersonaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId);
    Task<IReadOnlyList<PersonaResponseDto>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId);
    Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto, Guid propietarioUsuarioId);

    Task<PersonaResponseDto> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador);
    Task<IReadOnlyList<PersonaResponseDto>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, bool esAdministrador);
    Task<PersonaResponseDto> UpdateAsync(Guid id, UpdatePersonaDto dto, Guid propietarioUsuarioId, bool esAdministrador);
    Task<OrqelithCommon.Dto.PagedResponseDto<PersonaResponseDto>> PageAsync(PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador);
}
