using System;
using System.Text.RegularExpressions;

namespace OrqelithCommon.Realtime;

/// <summary>Reject log entries containing credential-bearing query parameters or bearer values, including encoded URL forms.</summary>
public static partial class RealtimeLogSafety
{
    [GeneratedRegex(@"\b(?:access[_-]?token|refresh[_-]?token)\b|\bauthorization\s*[=:]|\bbearer\s+\S+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CredentialMarker();

    public static bool IsCredentialProperty(string key) =>
        string.Equals(key, "Authorization", StringComparison.OrdinalIgnoreCase) || ContainsCredentialMarker(key);

    public static bool ContainsCredentialMarker(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return false;
        // URL decode at most twice to detect escaped query keys without changing request processing.
        for (var i = 0; i < 3; i++)
        {
            if (CredentialMarker().IsMatch(text))
                return true;
            string decoded;
            try
            {
                decoded = Uri.UnescapeDataString(text);
            }
            catch (UriFormatException) { return true; }
            if (decoded == text)
                break;
            text = decoded;
        }
        return false;
    }
}
