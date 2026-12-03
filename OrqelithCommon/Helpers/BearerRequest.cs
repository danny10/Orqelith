using System.Net.Http;
using System.Net.Http.Headers;

namespace OrqelithCommon.Helpers;

/// <summary>Creates an HTTP request with the supplied Bearer token. The caller owns disposal and authorization.</summary>
public static class BearerRequest
{
    public static HttpRequestMessage Create(HttpMethod method, string path, string token)
    {
        var authorization = new AuthenticationHeaderValue("Bearer", token);
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = authorization;
        return request;
    }
}
