using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using OrqelithCommon.Security;

namespace OrqelithCommon.Realtime;

/// <summary>Read-only hub: there is deliberately no JoinTenant or SubscribeToOrganization method.</summary>
[Authorize]
public sealed class TenantChangesHub : Hub
{
    private readonly TenantConnectionRegistry _registry;
    private readonly RealtimeServiceSettings _settings;
    public TenantChangesHub(TenantConnectionRegistry registry, RealtimeServiceSettings settings)
    {
        _registry = registry;
        _settings = settings;
    }

    // Read-only: helps diagnose exactly which logical session belongs to this WebSocket.
    // Returns only the caller's own session ID, never a JWT or another user's session.
    public Guid GetMySessionId()
    {
        if (!Guid.TryParse(Context.User?.FindFirst("sid")?.Value, out var sid))
            throw new HubException("La sesión actual no está disponible.");
        return sid;
    }

    public override async Task OnConnectedAsync()
    {
        var principal = Context.User;
        var request = Context.GetHttpContext()?.Request;
        var token = request is null ? null : RealtimeTokenReader.Read(request);
        if (principal?.Identity?.IsAuthenticated != true ||
            !Guid.TryParse(principal.FindFirst("org_id")?.Value, out var orgId) || orgId == Guid.Empty ||
            !Guid.TryParse(principal.FindFirst("sid")?.Value, out _) ||
            !Guid.TryParse(principal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out _) ||
            string.IsNullOrWhiteSpace(token) || !_settings.CanListen(principal))
        {
            Context.Abort();
            return;
        }
        _registry.Add(new ActiveTenantConnection(Context.ConnectionId, orgId, token, principal, Context));
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "org:" + orgId.ToString("N"));
            await base.OnConnectedAsync();
        }
        catch
        {
            _registry.Remove(Context.ConnectionId);
            throw;
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _registry.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
