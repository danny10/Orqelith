using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Dto;

namespace OrqelithCobros.Modules.Cobros.Repository;

public interface ICobroRepository
{
    Task<IReadOnlyList<Cobro>> GetAsync(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<(int Total, IReadOnlyList<Cobro> Registros)> PageAsync(CobrosListRequestDto request, Guid usuarioId, bool esAdministrador, CancellationToken cancellationToken = default);
    Task<Cobro?> TryUpdatePendienteAsync(Guid id, Guid usuarioId, byte[] rowVersion, string descripcion, DateOnly fechaVencimiento, DateTimeOffset fechaActualizacionUtc, bool esAdministrador);
    Task AddAsync(Cobro cobro);
    Task<int> SaveChangesAsync();
}
