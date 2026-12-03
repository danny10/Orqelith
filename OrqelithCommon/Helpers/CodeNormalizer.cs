using System.Text.RegularExpressions;
using OrqelithCommon.Exceptions;

namespace OrqelithCommon.Helpers;

public static class CodeNormalizer
{
    public static string Normalize(string? codigo)
    {
        var value = codigo?.Trim().ToUpperInvariant();
        if (value is null || !Regex.IsMatch(value, @"\A[A-Z0-9][A-Z0-9_-]{0,39}\z", RegexOptions.CultureInvariant))
            throw new BusinessException("El código debe contener de 1 a 40 letras ASCII, números, guion o guion bajo.");
        return value;
    }
}
