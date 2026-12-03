using System;
using System.Net;
using System.Net.Http;
using OrqelithCommon.Helpers;
using System.Threading;
using System.Threading.Tasks;

namespace OrqelithCommon.Realtime;

/// <summary>Single fail-closed validation path for event delivery and active socket monitoring.</summary>
internal sealed class TenantSessionValidator
{
    private readonly IHttpClientFactory _http;
    public TenantSessionValidator(IHttpClientFactory http) => _http = http;

    public async Task<bool> IsActiveAsync(string token, CancellationToken ct) =>
        await ValidateAsync(_http, token, ct) == RemoteSessionResult.Active;

    internal static async Task<RemoteSessionResult> ValidateAsync(IHttpClientFactory http, string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
            return RemoteSessionResult.Rejected;
        try
        {
            using var request = BearerRequest.Create(HttpMethod.Get, "api/auth/session/validate", token);
            using var response = await http.CreateClient("orqelith-auth-sessions").SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, ct);
            return response.StatusCode switch
            {
                HttpStatusCode.NoContent => RemoteSessionResult.Active,
                HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => RemoteSessionResult.Rejected,
                _ => RemoteSessionResult.Unavailable
            };
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            return RemoteSessionResult.Unavailable;
        }
    }
}

internal enum RemoteSessionResult
{
    Active, Rejected, Unavailable
}
