using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Orqelith.Tests.Shared;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.EmailSecurity.Services;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerPasswordRecoveryQueueTests
{
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task PersistsEncryptedWorkAcrossContextsAndFencesExpiredLeases()
    {
        var target = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("SQL aislado requerido."), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(target.ConnectionString).Options;
        var clock = new Clock();
        var keys = new EphemeralDataProtectionProvider(); // Test only; same key across the contexts in this test.
        await using var setup = new AuthDbContext(options);
        try
        {
            await setup.Database.MigrateAsync();
            Assert.Empty(await setup.Database.GetPendingMigrationsAsync());
            Assert.False(setup.Database.HasPendingModelChanges());
            const string email = "synthetic@example.test";
            await new PasswordRecoveryQueue(setup, keys, clock).EnqueueAsync(email);
            setup.ChangeTracker.Clear();
            Assert.DoesNotContain(email, (await setup.PasswordRecoveryRequests.SingleAsync()).ProtectedEmail);
            await using var firstDb = new AuthDbContext(options);
            await using var secondDb = new AuthDbContext(options);
            var first = new PasswordRecoveryQueue(firstDb, keys, clock);
            var second = new PasswordRecoveryQueue(secondDb, keys, clock);
            var lease = Assert.IsType<PasswordRecoveryLease>(await first.ClaimAsync(default));
            Assert.Equal(email, first.Unprotect(lease));
            Assert.Null(await second.ClaimAsync(default));
            clock.Now = clock.Now.AddMinutes(6);
            var renewed = Assert.IsType<PasswordRecoveryLease>(await second.ClaimAsync(default));
            Assert.Equal(lease.Id, renewed.Id);
            Assert.NotEqual(lease.LeaseId, renewed.LeaseId);
            Assert.False(await first.CompleteAsync(lease, default));
            Assert.True(await second.RetryAsync(renewed, default));
            Assert.Null(await first.ClaimAsync(default));
            clock.Now = clock.Now.AddMinutes(2);
            var retry = Assert.IsType<PasswordRecoveryLease>(await first.ClaimAsync(default));
            Assert.Equal(3, retry.AttemptCount);
            Assert.True(await first.CompleteAsync(retry, default));
            Assert.Empty(await setup.PasswordRecoveryRequests.AsNoTracking().ToListAsync());
        }
        finally { await setup.Database.EnsureDeletedAsync(); }
    }

    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task CapacityAndExpiryRemainBoundedAcrossWorkers()
    {
        var target = SqlTestDatabase.Create(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("SQL aislado requerido."), "OrqelithAuthTests_", SqlTestHost.LocalInstance);
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(target.ConnectionString).Options;
        var clock = new Clock();
        var keys = new EphemeralDataProtectionProvider();
        await using var setup = new AuthDbContext(options);
        try
        {
            await setup.Database.MigrateAsync();
            for (var i = 0; i < 64; i++)
            {
                await using var db = new AuthDbContext(options);
                await new PasswordRecoveryQueue(db, keys, clock).EnqueueAsync($"synthetic-{i}@example.test");
            }
            await using var fullDb = new AuthDbContext(options);
            await Assert.ThrowsAsync<RecoveryQueueUnavailableException>(() =>
                new PasswordRecoveryQueue(fullDb, keys, clock).EnqueueAsync("overflow@example.test"));
            Assert.Equal(64, await setup.PasswordRecoveryRequests.CountAsync());
            clock.Now = clock.Now.AddMinutes(31);
            await using var nextDb = new AuthDbContext(options);
            var queue = new PasswordRecoveryQueue(nextDb, keys, clock);
            await queue.EnqueueAsync("retry@example.test");
            for (var attempt = 1; attempt <= 5; attempt++)
            {
                var lease = Assert.IsType<PasswordRecoveryLease>(await queue.ClaimAsync(default));
                Assert.Equal(attempt, lease.AttemptCount);
                Assert.True(await queue.RetryAsync(lease, default));
                clock.Now = clock.Now.AddMinutes(5);
            }
            Assert.Null(await queue.ClaimAsync(default));
            Assert.Equal(0, await setup.PasswordRecoveryRequests.CountAsync());
        }
        finally { await setup.Database.EnsureDeletedAsync(); }
    }

}
