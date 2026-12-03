using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authentication.JwtBearer;
namespace OrqelithCommon.Realtime;

/// <summary>Browser WebSocket cannot set Authorization; accept access_token only for the dedicated hub path.</summary>
public static class RealtimeTokenReader
{
    public static string? Read(HttpRequest request)
    {
        var authorization = request.Headers.Authorization.ToString();
        if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return authorization[7..].Trim();
        return ReadHubQuery(request);
    }
    private static string? ReadHubQuery(HttpRequest request) =>
        (string.Equals(request.Path.Value, "/hubs/tenant", StringComparison.OrdinalIgnoreCase) ||
         string.Equals(request.Path.Value, "/hubs/tenant/negotiate", StringComparison.OrdinalIgnoreCase)) &&
        request.Query.TryGetValue("access_token", out var query) && query.Count == 1 &&
        !string.IsNullOrWhiteSpace(query[0]) ? query[0] : null;

    public static System.Threading.Tasks.Task OnMessageReceived(MessageReceivedContext context)
    {
        // Use precisely the same credential as remote session validation and the hub registry.
        var token = Read(context.HttpContext.Request);
        if (token is not null)
            context.Token = token;
        return System.Threading.Tasks.Task.CompletedTask;
    }
}
