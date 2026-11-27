using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;

namespace OrqelithAuth.Modules.Auth.Services;

public sealed class MfaSecretMigration(AuthDbContext db, MfaSecretProtector protector)
{
    // Run offline, on an explicitly selected DB, after backing up the DB and key ring.
    // Repeated runs validate ciphertext rather than double-encrypting it.
    public async Task<(int Protected, int AlreadyProtected, int Pending)> RunAsync(bool apply, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var rows = await db.Set<IdentityUserToken<Guid>>().Where(x =>
            x.LoginProvider == MfaSecretProtector.LoginProvider &&
            (x.Name == MfaSecretProtector.Authenticator || x.Name == MfaSecretProtector.RecoveryCodes) && x.Value != null).ToListAsync(ct);
        int changed = 0, existing = 0, pending = 0;
        foreach (var row in rows)
        {
            var value = row.Value!;
            if (value.StartsWith(MfaSecretProtector.Prefix, StringComparison.Ordinal))
            {
                _ = protector.Unprotect(row.UserId, row.Name, value);
                existing++;
            }
            else if (apply)
            {
                var encrypted = protector.Protect(row.UserId, row.Name, value);
                if (protector.Unprotect(row.UserId, row.Name, encrypted) != value)
                    throw new InvalidOperationException("Verificación de protección MFA fallida.");
                row.Value = encrypted;
                changed++;
            }
            else
                pending++;
        }
        if (apply)
            await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return (changed, existing, pending);
    }
}
