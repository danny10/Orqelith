using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace OrqelithCobros.Core;

internal static class FinancialRequestHash
{
    // Preserve the original default serializer, UTF-8 bytes and uppercase hexadecimal output.
    // The caller owns the historical payload shape and normalization rules.
    internal static string Compute<T>(T payload) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload))));
}
