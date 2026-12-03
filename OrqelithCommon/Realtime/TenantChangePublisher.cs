using System;
using System.Net.Http;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrqelithCommon.Security;
using OrqelithCommon.Constants;

namespace OrqelithCommon.Realtime;

public sealed record TenantChangeMessage(string Tipo, Guid Id, string Accion, DateTimeOffset FechaUtc);
public interface ITenantChangePublisher
{
    Task PublishAsync(Guid organizationId, string resource, string action, Guid resourceId, CancellationToken cancellationToken);
}

public sealed class RealtimeServiceSettings
{
    public string Service
    {
        get;
    }
    public RealtimeServiceSettings(string service) => Service = service;
    public bool CanListen(ClaimsPrincipal user) => Service == "Clientes"
        ? user.HasPermission(Permissions.ClientesRead)
        : user.HasPermission(Permissions.CobrosRead) || user.HasPermission(Permissions.PagosRead);
    public static bool RequiresResourceOwner(string resource) => resource is "cobro" or "pago";

    public static bool CanReceiveResource(ClaimsPrincipal principal, string resource, Guid? owner)
    {
        var permission = PermissionFor(resource);
        if (principal.Identity?.IsAuthenticated != true || permission is null || !principal.HasPermission(permission))
            return false;
        if (!RequiresResourceOwner(resource))
            return true;
        if (owner is null || owner == Guid.Empty)
            return false;
        return principal.HasAdministrativeRole() ||
            (Guid.TryParse(principal.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) && id == owner);
    }

    public static string? PermissionFor(string resource) => resource switch
    {
        "persona" or "empresa" => Permissions.ClientesRead,
        "cobro" => Permissions.CobrosRead,
        "pago" => Permissions.PagosRead,
        _ => null
    };
}

/// <summary>
/// Validates every potential recipient against Auth immediately BEFORE delivery. If a session was
/// revoked, its connection is aborted; no tenant information is broadcast to that socket.
/// Notifications are best-effort invalidations; GET remains the authoritative source.
/// </summary>
internal sealed class TenantChangePublisher : ITenantChangePublisher
{
    private readonly TenantConnectionRegistry _registry;
    private readonly IHubContext<TenantChangesHub> _hub;
    private readonly TenantSessionValidator _validator;
    private readonly ILogger<TenantChangePublisher> _logger;
    private readonly IRealtimeResourceOwner? _owner;
    private readonly TimeProvider _clock;
    public TenantChangePublisher(TenantConnectionRegistry registry, IHubContext<TenantChangesHub> hub,
        TenantSessionValidator validator, ILogger<TenantChangePublisher> logger, IRealtimeResourceOwner? owner = null, TimeProvider? clock = null)
    {
        _registry = registry;
        _hub = hub;
        _validator = validator;
        _logger = logger;
        _owner = owner;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task PublishAsync(Guid orgId, string resource, string action, Guid id, CancellationToken ct)
    {
        var permission = RealtimeServiceSettings.PermissionFor(resource);
        if (orgId == Guid.Empty || id == Guid.Empty || permission is null)
            return;
        var subscribers = _registry.ForOrganization(orgId);
        if (subscribers.Length == 0)
            return;
        Guid? owner = null;
        if (RealtimeServiceSettings.RequiresResourceOwner(resource))
        {
            // Resolve once after commit using the request tenant. Missing resolver/record fails closed.
            if (_owner is null)
                return;
            owner = await _owner.FindOwnerAsync(orgId, id, ct);
            if (owner is null || owner == Guid.Empty)
                return;
        }
        var message = new TenantChangeMessage(resource + ".changed", id, action, _clock.GetUtcNow());
        foreach (var subscriber in subscribers)
        {
            // No notification (nor disconnect) merely because this resource is not visible to the caller.
            if (!RealtimeServiceSettings.CanReceiveResource(subscriber.Principal, resource, owner))
                continue;
            // The claims bound to the connection are immutable; Auth confirms they are STILL valid.
            if (!await _validator.IsActiveAsync(subscriber.AccessToken, ct))
            {
                _registry.Remove(subscriber.Id);
                subscriber.Caller.Abort();
                continue;
            }
            try
            {
                await _hub.Clients.Client(subscriber.Id).SendCoreAsync("entity.changed",
                    new object?[] { message }, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning("No se pudo entregar el aviso de cambio a una conexión SignalR.");
                _registry.Remove(subscriber.Id);
                subscriber.Caller.Abort();
            }
        }
    }


}

public static class TenantRealtimeServiceCollectionExtensions
{
    /// <summary>Register after AddOrqelithRemoteSessionValidation, which adds the Auth HttpClient.</summary>
    public static IServiceCollection AddOrqelithTenantRealtime(this IServiceCollection services, string service)
    {
        if (service != "Clientes" && service != "Cobros")
            throw new ArgumentOutOfRangeException(nameof(service));
        services.AddSignalR(options => options.EnableDetailedErrors = false);
        services.AddSingleton(new RealtimeServiceSettings(service));
        services.AddSingleton<TenantConnectionRegistry>();
        services.AddSingleton<TenantSessionValidator>();
        services.AddHostedService<TenantSessionRevocationMonitor>();
        services.AddScoped<ITenantChangePublisher, TenantChangePublisher>();
        return services;
    }
}
