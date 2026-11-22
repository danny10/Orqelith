using System;
using System.Collections.Concurrent;
using System.Linq;
using Microsoft.AspNetCore.SignalR;
namespace OrqelithCommon.Realtime;

internal sealed record ActiveTenantConnection(string Id, Guid OrganizationId, string AccessToken,
    System.Security.Claims.ClaimsPrincipal Principal, HubCallerContext Caller);

/// <summary>Registry exists only in RAM. Tokens are never logged or sent to subscribers.</summary>
public sealed class TenantConnectionRegistry
{
    private readonly ConcurrentDictionary<string, ActiveTenantConnection> _connections = new();
    internal void Add(ActiveTenantConnection connection) => _connections[connection.Id] = connection;
    internal void Remove(string id) => _connections.TryRemove(id, out _);
    internal ActiveTenantConnection[] Snapshot() => _connections.Values.ToArray();
    internal ActiveTenantConnection[] ForOrganization(Guid id) => _connections.Values
        .Where(c => c.OrganizationId == id).ToArray();
}
