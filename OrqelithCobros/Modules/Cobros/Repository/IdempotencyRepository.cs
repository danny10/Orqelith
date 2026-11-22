using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Entities;

namespace OrqelithCobros.Modules.Cobros.Repository;

public sealed class IdempotencyRepository : IIdempotencyRepository
{
    private readonly CobrosDbContext _db;
    public IdempotencyRepository(CobrosDbContext db) => _db = db;
    public Task<IdempotencyRecord?> GetAsync(Guid userId, string key) =>
        _db.IdempotencyRecords.AsNoTracking().Include(x => x.Cobro)
            .FirstOrDefaultAsync(x => x.UsuarioId == userId && x.Clave == key);
    public async Task AddAsync(IdempotencyRecord entity) => await _db.IdempotencyRecords.AddAsync(entity);
}
