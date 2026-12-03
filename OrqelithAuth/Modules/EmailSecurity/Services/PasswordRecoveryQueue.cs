using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.EmailSecurity.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.EmailSecurity.Services;

public interface IPasswordRecoveryQueue
{
    Task EnqueueAsync(string email);
    Task<PasswordRecoveryLease?> ClaimAsync(CancellationToken cancellationToken);
    Task PurgeAsync(CancellationToken cancellationToken);
    string Unprotect(PasswordRecoveryLease lease);
    Task<bool> CompleteAsync(PasswordRecoveryLease lease, CancellationToken cancellationToken);
    Task<bool> RetryAsync(PasswordRecoveryLease lease, CancellationToken cancellationToken);
}

public sealed class PasswordRecoveryLease(Guid id, Guid leaseId, string protectedEmail, int attemptCount, DateTimeOffset expiresUtc)
{
    public Guid Id { get; } = id;
    public Guid LeaseId { get; } = leaseId;
    public string ProtectedEmail { get; } = protectedEmail;
    public int AttemptCount { get; } = attemptCount;
    public DateTimeOffset ExpiresUtc { get; } = expiresUtc;
}

/// <summary>Auth-owned SQL queue. Stores only protected addresses, not reset tokens.</summary>
public sealed class PasswordRecoveryQueue(AuthDbContext db, IDataProtectionProvider keys, TimeProvider clock) : IPasswordRecoveryQueue
{
    private const int Capacity = 64;
    private const int MaxAttempts = 5;
    private static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);
    private IDataProtector Protector(Guid id) => keys.CreateProtector("Orqelith.PasswordRecoveryQueue.v1", id.ToString("D"));

    public async Task EnqueueAsync(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256)
            throw new BusinessException("Correo de recuperación inválido.");
        var now = clock.GetUtcNow();
        var id = Guid.NewGuid();
        var request = new PasswordRecoveryRequest
        {
            Id = id,
            ProtectedEmail = Protector(id).Protect(email),
            CreatedUtc = now,
            ExpiresUtc = now.AddMinutes(30),
            AvailableUtc = now
        };
        try
        {
            // Range locks protect the global bound across concurrent API instances.
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            // One bounded enqueue at a time; worker claims do not hold this lock during delivery.
            await db.Database.ExecuteSqlRawAsync(@"
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource='Orqelith.PasswordRecovery.Enqueue', @LockMode='Exclusive', @LockOwner='Transaction', @LockTimeout=2000;
                IF @result < 0 THROW 51003, 'Recovery queue unavailable.', 1;");
            await PurgeExpiredAsync(now, default);
            if (await db.PasswordRecoveryRequests.CountAsync() >= Capacity)
                throw new RecoveryQueueUnavailableException();
            db.PasswordRecoveryRequests.Add(request);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (Exception ex) when (ex is DbUpdateException or SqlException or TimeoutException)
        {
            // Do not disclose account, ciphertext, query or connection details.
            throw new RecoveryQueueUnavailableException();
        }
    }

    public async Task<PasswordRecoveryLease?> ClaimAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await PurgeExpiredAsync(now, cancellationToken);
        var candidate = await db.PasswordRecoveryRequests.AsNoTracking()
            .Where(r => r.AvailableUtc <= now && r.ExpiresUtc > now && r.AttemptCount < MaxAttempts)
            .OrderBy(r => r.AvailableUtc).ThenBy(r => r.CreatedUtc).ThenBy(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (candidate is null)
            return null;
        var lease = Guid.NewGuid();
        // Compare-and-set avoids double claim even with multiple workers. No transaction held across SMTP.
        var changed = await db.PasswordRecoveryRequests.Where(r => r.Id == candidate.Id && r.AvailableUtc <= now &&
                r.ExpiresUtc > now && r.AttemptCount == candidate.AttemptCount && r.LeaseId == candidate.LeaseId)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.LeaseId, (Guid?)lease)
                .SetProperty(r => r.AvailableUtc, now.Add(LeaseDuration))
                .SetProperty(r => r.AttemptCount, r => r.AttemptCount + 1), cancellationToken);
        return changed == 1 ? new PasswordRecoveryLease(candidate.Id, lease, candidate.ProtectedEmail,
            candidate.AttemptCount + 1, candidate.ExpiresUtc) : null;
    }

    public string Unprotect(PasswordRecoveryLease lease) => Protector(lease.Id).Unprotect(lease.ProtectedEmail);

    private IQueryable<PasswordRecoveryRequest> Owned(PasswordRecoveryLease lease) => db.PasswordRecoveryRequests
        .Where(r => r.Id == lease.Id && r.LeaseId == lease.LeaseId);

    public async Task<bool> CompleteAsync(PasswordRecoveryLease lease, CancellationToken cancellationToken) =>
        await Owned(lease).ExecuteDeleteAsync(cancellationToken) == 1;

    public async Task<bool> RetryAsync(PasswordRecoveryLease lease, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var next = now.AddSeconds(15 * (1 << Math.Clamp(lease.AttemptCount - 1, 0, 4)));
        if (lease.AttemptCount >= MaxAttempts || next >= lease.ExpiresUtc)
            return await CompleteAsync(lease, cancellationToken);
        return await Owned(lease).ExecuteUpdateAsync(s => s.SetProperty(r => r.LeaseId, (Guid?)null)
            .SetProperty(r => r.AvailableUtc, next), cancellationToken) == 1;
    }

    public async Task PurgeAsync(CancellationToken cancellationToken) =>
        _ = await PurgeExpiredAsync(clock.GetUtcNow(), cancellationToken);

    private Task<int> PurgeExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        db.PasswordRecoveryRequests.Where(r => r.ExpiresUtc <= now || (r.AttemptCount >= MaxAttempts && r.AvailableUtc <= now))
            .ExecuteDeleteAsync(cancellationToken);
}

public sealed class RecoveryQueueUnavailableException : AppException
{
    public RecoveryQueueUnavailableException() : base("Recuperación temporalmente no disponible.", 503) { }
}
