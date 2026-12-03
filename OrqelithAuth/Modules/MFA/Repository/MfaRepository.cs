using System.Data;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.MFA.Repository;

public sealed class MfaRepository(AuthDbContext db)
{
    public Task<IDbContextTransaction> BeginChangeAsync() =>
        db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

    internal Task LockAccountAsync(string normalizedEmail) => AccountSecurityLock.AcquireAsync(db, normalizedEmail);

    internal async Task<bool> ReloadAsync(Usuario user)
    {
        var entry = db.Entry(user);
        await entry.ReloadAsync();
        return entry.State != EntityState.Detached;
    }

    public async Task SaveChangeAsync(AuditEvent audit)
    {
        db.EventosAuditoria.Add(audit);
        await db.SaveChangesAsync();
    }
}
