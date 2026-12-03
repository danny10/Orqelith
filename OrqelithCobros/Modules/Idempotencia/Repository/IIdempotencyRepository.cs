using System;
using System.Threading.Tasks;
using OrqelithCobros.Modules.Cobros.Entities;

namespace OrqelithCobros.Modules.Cobros.Repository;

public interface IIdempotencyRepository
{
    Task<IdempotencyRecord?> GetAsync(Guid userId, string key);
    Task AddAsync(IdempotencyRecord entity);
}
