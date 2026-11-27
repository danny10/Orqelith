using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;

namespace OrqelithCommon.Realtime;

/// <summary>Single fail-closed validation path for event delivery and active socket monitoring.</summary>
internal sealed class TenantSessionValidator
{
    private readonly IHttpClientFactory _http;
    public TenantSessionValidator(IHttpClientFactory http) => _http = http;

    public async Task<bool> IsActiveAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/session/validate");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await _http.CreateClient("orqelith-auth-sessions").SendAsync(
                request, HttpCompletionOption.ResponseHeadersRead, ct);
            return response.StatusCode == HttpStatusCode.NoContent;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or OperationCanceledException)
        {
            return false;
        }
    }
}
