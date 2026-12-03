using System;
using System.Collections.Generic;

namespace OrqelithCommon.Security;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string SigningAlgorithm { get; set; } = "HS256";
    public string RsaSigningKeyId { get; set; } = string.Empty;
    // PKCS#8 DER, base64. Auth only; never commit or log.
    public string RsaPrivateKey { get; set; } = string.Empty;
    // SubjectPublicKeyInfo DER, base64, keyed by explicit kid.
    public Dictionary<string, string> RsaPublicKeys { get; set; } = new(StringComparer.Ordinal);
    public DateTimeOffset? AcceptLegacyUntilUtc
    {
        get; set;
    }
    // Auth only. Preserve the exact legacy Key value when first migrating.
    public string RefreshDeliveryKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
}
