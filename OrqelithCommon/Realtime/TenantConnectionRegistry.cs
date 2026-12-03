using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.SignalR;
namespace OrqelithCommon.Realtime;

internal sealed record ActiveTenantConnection(string Id, Guid OrganizationId, string AccessToken,
    System.Security.Claims.ClaimsPrincipal Principal, HubCallerContext Caller);

/// <summary>Single-process registry. A tenant lookup copies only its own connections.
/// The lock protects both indexes; no network or asynchronous work runs under it.</summary>
public sealed class TenantConnectionRegistry
{
    private readonly object _gate = new();
    private readonly Dictionary<string, ActiveTenantConnection> _connections = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, HashSet<string>> _organizations = new();

    internal void Add(ActiveTenantConnection connection)
    {
        lock (_gate)
        {
            RemoveCore(connection.Id);
            _connections.Add(connection.Id, connection);
            if (!_organizations.TryGetValue(connection.OrganizationId, out var ids))
            {
                ids = new HashSet<string>(StringComparer.Ordinal);
                _organizations.Add(connection.OrganizationId, ids);
            }
            ids.Add(connection.Id);
        }
    }

    internal void Remove(string id)
    {
        lock (_gate)
            RemoveCore(id);
    }

    private void RemoveCore(string id)
    {
        if (!_connections.Remove(id, out var connection))
            return;
        var ids = _organizations[connection.OrganizationId];
        ids.Remove(id);
        if (ids.Count == 0)
            _organizations.Remove(connection.OrganizationId);
    }

    internal ActiveTenantConnection[] Snapshot()
    {
        lock (_gate)
            return _connections.Values.ToArray();
    }

    internal ActiveTenantConnection[] ForOrganization(Guid id)
    {
        lock (_gate)
            return _organizations.TryGetValue(id, out var ids)
                ? ids.Select(connectionId => _connections[connectionId]).ToArray()
                : Array.Empty<ActiveTenantConnection>();
    }
}
