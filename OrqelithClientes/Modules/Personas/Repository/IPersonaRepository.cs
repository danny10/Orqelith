using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Repository;

public interface IPersonaRepository
{
    Task<Persona?> GetByIdAsync(Guid id, Guid propietarioUsuarioId);
    Task<Persona?> GetByDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId);
    Task<IReadOnlyList<Persona>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId);
    Task<(int Total, IReadOnlyList<Persona> Registros)> PageAsync(PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador);
    Task AddAsync(Persona persona);
    Task SaveChangesAsync();

    Task<Persona?> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador);
    Task<IReadOnlyList<Persona>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, bool esAdministrador);
}
