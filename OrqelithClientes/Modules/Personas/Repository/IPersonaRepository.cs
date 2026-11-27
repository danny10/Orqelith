using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Personas.Entities;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithClientes.Modules.Personas.Repository;

public interface IPersonaRepository
{
    Task<Persona?> GetByIdAsync(Guid id, Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    Task<Persona?> GetByDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId);
    Task<IReadOnlyList<Persona>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, CancellationToken cancellationToken = default);
    Task<(int Total, IReadOnlyList<Persona> Registros)> PageAsync(PersonasListRequestDto request, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task AddAsync(Persona persona);
    Task SaveChangesAsync();

    Task<Persona?> GetByIdAsync(Guid id, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Persona>> ListAsync(TipoPersona? tipo, Guid propietarioUsuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
}
