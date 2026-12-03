using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using OrqelithAuth.Modules.Users.Entities;
using OrqelithCommon.Exceptions;

namespace OrqelithAuth.Modules.MFA.Services;

// Call only inside the existing account transaction/lock. Identity remains the TOTP verifier.
public static class MfaCredentialService
{
    // Identity accepts 30-second steps with a +/-2 step tolerance. Retain a consumed
    // value longer than its maximum 150-second acceptance interval, including boundary skew.
    private const long ReplayRetentionSeconds = 180;
    private sealed class UsedCode
    {
        public string Hash { get; set; } = string.Empty;
        public long AcceptedAt
        {
            get; set;
        }
        public UsedCode()
        {
        }
    }

    public static async Task<bool> ConsumeTotpAsync(UserManager<Usuario> users, Usuario user, string code, TimeProvider? clock = null)
    {
        if (code.Length != 6 || code.Any(c => c < '0' || c > '9'))
            return false;
        if (!await users.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultAuthenticatorProvider, code))
            return false;
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key))
            return false;
        var hash = Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(key), Encoding.ASCII.GetBytes(code)));
        var now = (clock ?? TimeProvider.System).GetUtcNow().ToUnixTimeSeconds();
        var history = user.MfaReplayState is null ? new List<UsedCode>() :
            JsonSerializer.Deserialize<List<UsedCode>>(user.MfaReplayState) ?? throw new BusinessException("Estado MFA no disponible.");
        // Fail closed if the server clock moved backward or the persisted state is inconsistent.
        if (history.Any(x => x.AcceptedAt > now))
            return false;
        history.RemoveAll(x => now - x.AcceptedAt >= ReplayRetentionSeconds);
        if (history.Any(x => x.Hash == hash) || history.Count >= 16)
            return false;
        history.Add(new UsedCode { Hash = hash, AcceptedAt = now });
        user.MfaReplayState = JsonSerializer.Serialize(history);
        await SaveAsync(users, user);
        return true;
    }

    internal static bool IsRecoveryCode(string code) => code.Length == 32 && code.All(Uri.IsHexDigit);

    public static async Task<bool> ConsumeLoginFactorAsync(UserManager<Usuario> users, Usuario user, string code, TimeProvider? clock = null)
    {
        if (code.Length == 6)
            return await ConsumeTotpAsync(users, user, code, clock);
        if (!IsRecoveryCode(code))
            return false;
        var hash = RecoveryHash(code.ToUpperInvariant());
        var hashes = (user.MfaRecoveryHashes ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
        var index = hashes.FindIndex(value => CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(value), Encoding.ASCII.GetBytes(hash)));
        if (index < 0)
            return false;
        hashes.RemoveAt(index);
        user.MfaRecoveryHashes = string.Join(',', hashes);
        await SaveAsync(users, user);
        return true;
    }

    public static async Task<string[]> GenerateRecoveryCodesAsync(UserManager<Usuario> users, Usuario user)
    {
        var codes = new HashSet<string>(StringComparer.Ordinal);
        while (codes.Count < 10)
            codes.Add(Convert.ToHexString(RandomNumberGenerator.GetBytes(16)));
        var result = codes.ToArray();
        user.MfaRecoveryHashes = string.Join(',', result.Select(RecoveryHash));
        await SaveAsync(users, user);
        return result;
    }

    private static string RecoveryHash(string code) => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(code)));
    private static async Task SaveAsync(UserManager<Usuario> users, Usuario user)
    {
        if (!(await users.UpdateAsync(user)).Succeeded)
            throw new BusinessException("No fue posible actualizar la protección MFA.");
    }
}
