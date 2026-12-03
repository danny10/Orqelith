using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Entities;

namespace OrqelithClientes.Modules.Personas.Repository;

public interface IPersonaRepository
{
    Task<bool> ExistsDocumentoAsync(string tipoDocumento, string numeroDocumento, Guid propietarioUsuarioId);
    Task<IReadOnlyList<Persona>> GetAsync(PersonasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, bool tracked = false, CancellationToken cancellationToken = default);
    Task<(int Total, IReadOnlyList<Persona> Registros)> PageAsync(PersonasListRequestDto request, Guid propietarioUsuarioId,
        bool esAdministrador, CancellationToken cancellationToken = default);
    Task AddAsync(Persona persona);
    Task<int> SaveChangesAsync();
}
