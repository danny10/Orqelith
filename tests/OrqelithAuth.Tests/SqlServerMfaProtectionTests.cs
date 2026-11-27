using System.Buffers.Binary;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OrqelithAuth.Core;
using OrqelithAuth.Modules.Auth.Repository;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithAuth.Modules.Users.Entities;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SqlServerMfaProtectionTests
{
    [AuthSqlServerFact, Trait("Category", "SqlServer")]
    public async Task ExistingAuthenticatorMigratesAndIdentityStoreKeepsItEncrypted()
    {
        var cs = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("ORQELITH_TEST_SQL_CONNECTION") ?? throw new InvalidOperationException("SQL aislado requerido."));
        var host = cs.DataSource.Trim().ToLowerInvariant();
        if (!(host is "localhost" or "." or "(local)" or "127.0.0.1" || host.StartsWith("localhost\\") || host.StartsWith(".\\")))
            throw new InvalidOperationException("Solo SQL local.");
        cs.InitialCatalog = "OrqelithAuthTests_" + Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(cs.ConnectionString).Options;
        await using var db = new AuthDbContext(options);
        try
        {
            await db.Database.MigrateAsync();
            var user = new Usuario
            {
                Id = Guid.NewGuid(),
                NombreCompleto = "Prueba",
                UserName = "mfa-test",
                NormalizedUserName = "MFA-TEST",
                Activo = true
            };
            var seed = RandomNumberGenerator.GetBytes(20);
            var original = Base32(seed);
            db.Users.Add(user);
            db.Set<IdentityUserToken<Guid>>().Add(new()
            {
                UserId = user.Id,
                LoginProvider = MfaSecretProtector.LoginProvider,
                Name = MfaSecretProtector.Authenticator,
                Value = original
            });
            await db.SaveChangesAsync();
            var protector = new MfaSecretProtector(new EphemeralDataProtectionProvider());
            var migration = new MfaSecretMigration(db, protector);
            Assert.Equal(1, (await migration.RunAsync(false)).Pending);
            Assert.Equal(1, (await migration.RunAsync(true)).Protected);
            Assert.Equal(1, (await migration.RunAsync(true)).AlreadyProtected);
            db.ChangeTracker.Clear();
            using var store = new ProtectedIdentityUserStore(db, protector, new IdentityErrorDescriber());
            Assert.Equal(original, await store.GetAuthenticatorKeyAsync(user, default));
            using var manager = new UserManager<Usuario>(store, Options.Create(new IdentityOptions()),
                new PasswordHasher<Usuario>(), [], [], new UpperInvariantLookupNormalizer(),
                new IdentityErrorDescriber(), null!, NullLogger<UserManager<Usuario>>.Instance);
            var totp = new AuthenticatorTokenProvider<Usuario>();
            Assert.True(await totp.ValidateAsync("TwoFactor", CurrentTotp(seed), manager, user));
            var newValue = Base32(RandomNumberGenerator.GetBytes(20));
            await store.SetAuthenticatorKeyAsync(user, newValue, default);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var raw = await db.Set<IdentityUserToken<Guid>>().SingleAsync(x => x.UserId == user.Id);
            Assert.StartsWith(MfaSecretProtector.Prefix, raw.Value!);
            Assert.NotEqual(newValue, raw.Value);
            Assert.Equal(newValue, await store.GetAuthenticatorKeyAsync(user, default));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }
    private static string Base32(byte[] bytes)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var result = new System.Text.StringBuilder();
        int buffer = 0, bits = 0;
        foreach (byte value in bytes)
        {
            buffer = (buffer << 8) | value;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                result.Append(alphabet[(buffer >> bits) & 31]);
            }
        }
        if (bits > 0)
            result.Append(alphabet[(buffer << (5 - bits)) & 31]);
        return result.ToString();
    }
    private static string CurrentTotp(byte[] seed)
    {
        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        var hash = HMACSHA1.HashData(seed, counter); // TOTP per RFC 6238; not a password hash.
        var offset = hash[^1] & 15;
        int number = BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(offset, 4)) & int.MaxValue;
        return (number % 1000000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }
}
