using System;
using System.Globalization;
using OrqelithCobros.Core;
using OrqelithCobros.Modules.Cobros.Dto;

namespace OrqelithCobros.Modules.Cobros.Services;

internal static class CobroRequestHash
{
    // The service validates the amount before computing this hash. All other fields
    // retain the original serializer and payload shape. Payments already use F2.
    internal static string Compute(CreateCobroDto dto) => FinancialRequestHash.Compute(
        dto.WithAmount(decimal.Parse(dto.ValorTotal.ToString("F2", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)));

    internal static bool Matches(CreateCobroDto dto, string canonicalHash, string storedHash)
    {
        if (string.Equals(canonicalHash, storedHash, StringComparison.Ordinal) ||
            string.Equals(FinancialRequestHash.Compute(dto), storedHash, StringComparison.Ordinal))
            return true;

        // Historical hashes used the decimal scale sent in the request. Try only
        // exactly equivalent, representable decimal values, never rounded amounts.
        // This bounded compatibility path runs only when a key already exists.
        for (var scale = 0; scale <= 28; scale++)
        {
            if (scale == 2)
                continue;
            var text = dto.ValorTotal.ToString("F" + scale.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
            if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
                amount != dto.ValorTotal || ((decimal.GetBits(amount)[3] >> 16) & 0xff) != scale)
                continue;
            if (string.Equals(FinancialRequestHash.Compute(dto.WithAmount(amount)), storedHash, StringComparison.Ordinal))
                return true;
        }
        return false;
    }
}
