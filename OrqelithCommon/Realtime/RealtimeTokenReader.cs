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
        if (request.Path.StartsWithSegments("/hubs/tenant", StringComparison.OrdinalIgnoreCase) &&
            request.Query.TryGetValue("access_token", out var query) && query.Count == 1 &&
            !string.IsNullOrWhiteSpace(query[0]))
            return query[0];
        return null;
    }
    public static System.Threading.Tasks.Task OnMessageReceived(MessageReceivedContext context)
    {
        if (context.HttpContext.Request.Path.StartsWithSegments("/hubs/tenant", StringComparison.OrdinalIgnoreCase) &&
            context.HttpContext.Request.Query.TryGetValue("access_token", out var query) &&
            query.Count == 1 && !string.IsNullOrWhiteSpace(query[0]))
            context.Token = query[0];
        return System.Threading.Tasks.Task.CompletedTask;
    }
}
