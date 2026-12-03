using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;

namespace OrqelithAuth.Modules.EmailSecurity.Repository;

public sealed class EmailSecurityRepository(AuthDbContext db, TimeProvider? clock = null)
{
    public Task<IDbContextTransaction> BeginResetAsync() => db.Database.BeginTransactionAsync();

    public Task<int> RevokeSessionsAsync(Guid userId)
    {
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        return db.RefreshTokens.Where(r => r.UsuarioId == userId && r.RevocadoUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevocadoUtc, (DateTimeOffset?)now));
    }

    public async Task SaveAuditAsync(AuditEvent audit)
    {
        db.EventosAuditoria.Add(audit);
        await db.SaveChangesAsync();
    }
}
