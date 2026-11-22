using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Dto;

namespace OrqelithCobros.Modules.Cobros.Repository;

public interface ICobroRepository
{
    Task<Cobro?> GetByIdAsync(Guid id, Guid usuarioId);
    Task<IReadOnlyList<Cobro>> GetByPersonaAsync(Guid personaId, Guid usuarioId);
    Task<bool> TryUpdatePendienteAsync(Guid id, Guid usuarioId, string descripcion, DateOnly fechaVencimiento, DateTimeOffset fechaActualizacionUtc);
    Task<(int Total, IReadOnlyList<Cobro> Registros)> PageByPersonaAsync(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador);
    Task AddAsync(Cobro cobro);
    Task SaveChangesAsync();

    Task<Cobro?> GetByIdAsync(Guid id, Guid usuarioId, bool esAdministrador);
    Task<IReadOnlyList<Cobro>> GetByPersonaAsync(Guid personaId, Guid usuarioId, bool esAdministrador);
    Task<bool> TryUpdatePendienteAsync(Guid id, Guid usuarioId, string descripcion, DateOnly fechaVencimiento, DateTimeOffset fechaActualizacionUtc, bool esAdministrador);
}
