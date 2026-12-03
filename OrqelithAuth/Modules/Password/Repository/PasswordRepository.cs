using System.Data;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auditoria.Entities;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;

namespace OrqelithAuth.Modules.Password.Repository;

public sealed class PasswordRepository(AuthDbContext db)
{
    public Task<IDbContextTransaction> BeginChangeAsync() =>
        db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

    public async Task LockAccountAsync(string normalizedEmail) =>
        await AccountSecurityLock.AcquireAsync(db, normalizedEmail);

    public Task ReloadAsync(Usuario user) => db.Entry(user).ReloadAsync();

    public async Task SaveAuditAsync(AuditEvent audit)
    {
        db.EventosAuditoria.Add(audit);
        await db.SaveChangesAsync();
    }
}
