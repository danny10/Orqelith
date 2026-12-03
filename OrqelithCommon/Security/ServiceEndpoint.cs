using System;

namespace OrqelithCommon.Security;

/// <summary>Validate trusted service configuration, not arbitrary URLs provided by a request.</summary>
public static class ServiceEndpoint
{
    public static Uri Validate(string? address, bool development, bool allowDockerHttp, string dockerHost, string setting)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException($"{setting} requiere una URL absoluta sin credenciales, consulta ni fragmento.");
        if (uri.Scheme == Uri.UriSchemeHttps)
            return uri;
        if (development && uri.Scheme == Uri.UriSchemeHttp &&
            (uri.IsLoopback || (allowDockerHttp && uri.Port == 8080 && string.Equals(uri.Host, dockerHost, StringComparison.OrdinalIgnoreCase))))
            return uri;
        throw new InvalidOperationException($"{setting} requiere HTTPS (HTTP local de Development o Docker opt-in únicamente).");
    }
}
