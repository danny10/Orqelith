using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using OrqelithCommon.Constants;
using OrqelithCommon.Realtime;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class TenantDeliveryTests
{
    private sealed class Reply : HttpMessageHandler
    {
        internal readonly List<string> Tokens = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = request.Headers.Authorization!.Parameter!;
            Tokens.Add(token);
            return Task.FromResult(new HttpResponseMessage(token == "revoked" ? HttpStatusCode.Unauthorized : HttpStatusCode.NoContent));
        }
    }

    private static (TenantChangesHub Hub, Mock<HubCallerContext> Caller) Connection(TenantConnectionRegistry registry,
        string id, Guid tenant, Guid owner, string token, bool permission = true)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, owner.ToString()), new(ClaimTypes.Role, Roles.Operador),
            new("org_id", tenant.ToString()), new("sid", Guid.NewGuid().ToString()) };
        if (permission)
            claims.Add(new Claim(Permissions.ClaimType, Permissions.CobrosRead));
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var request = new DefaultHttpContext();
        request.Request.Path = "/hubs/tenant";
        request.Request.Headers.Authorization = "Bearer " + token;
        var feature = new Mock<IHttpContextFeature>();
        feature.SetupGet(f => f.HttpContext).Returns(request);
        var features = new FeatureCollection();
        features.Set(feature.Object);
        var caller = new Mock<HubCallerContext>();
        caller.SetupGet(c => c.Features).Returns(features);
        caller.SetupGet(c => c.User).Returns(principal);
        caller.SetupGet(c => c.ConnectionId).Returns(id);
        var groups = new Mock<IGroupManager>();
        groups.Setup(g => g.AddToGroupAsync(id, "org:" + tenant.ToString("N"), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var hub = new TenantChangesHub(registry, new RealtimeServiceSettings("Cobros")) { Context = caller.Object, Groups = groups.Object };
        return (hub, caller);
    }

    [Fact]
    public async Task DeliveryRevalidatesOnlyEligibleTenantAndOwnerAndRemovesRevokedConnection()
    {
        var org = Guid.NewGuid();
        var owner = Guid.NewGuid();
        var resource = Guid.NewGuid();
        var reply = new Reply();
        var sender = new Mock<ISingleClientProxy>(MockBehavior.Strict);
        sender.Setup(s => s.SendCoreAsync("entity.changed", It.Is<object?[]>(args => args.Length == 1 &&
            args[0] is TenantChangeMessage && ((TenantChangeMessage)args[0]!).Id == resource), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var clients = new Mock<IHubClients>(MockBehavior.Strict);
        clients.Setup(c => c.Client("eligible")).Returns(sender.Object);
        var hubContext = new Mock<IHubContext<TenantChangesHub>>();
        hubContext.SetupGet(h => h.Clients).Returns(clients.Object);
        var ownerResolver = new Mock<IRealtimeResourceOwner>(MockBehavior.Strict);
        ownerResolver.Setup(o => o.FindOwnerAsync(org, resource, It.IsAny<CancellationToken>())).ReturnsAsync(owner);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpClient("orqelith-auth-sessions", c => c.BaseAddress = new Uri("https://auth.example.test/"))
            .ConfigurePrimaryHttpMessageHandler(() => reply);
        services.AddOrqelithTenantRealtime("Cobros");
        services.AddSingleton(hubContext.Object);
        services.AddSingleton(ownerResolver.Object);
        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var registry = provider.GetRequiredService<TenantConnectionRegistry>();
        var eligible = Connection(registry, "eligible", org, owner, "active");
        var revoked = Connection(registry, "revoked", org, owner, "revoked");
        var wrongTenant = Connection(registry, "other-tenant", Guid.NewGuid(), owner, "other-tenant");
        var wrongOwner = Connection(registry, "other-owner", org, Guid.NewGuid(), "other-owner");
        var denied = Connection(registry, "denied", org, owner, "denied", false);
        var failed = Connection(registry, "failed", org, owner, "failed");
        var failingGroups = new Mock<IGroupManager>();
        failingGroups.Setup(g => g.AddToGroupAsync("failed", "org:" + org.ToString("N"), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("synthetic registration failure"));
        failed.Hub.Groups = failingGroups.Object;
        await Assert.ThrowsAsync<InvalidOperationException>(() => failed.Hub.OnConnectedAsync());
        foreach (var c in new[] { eligible, revoked, wrongTenant, wrongOwner, denied })
            await c.Hub.OnConnectedAsync();
        denied.Caller.Verify(c => c.Abort(), Times.Once);
        var publisher = scope.ServiceProvider.GetRequiredService<ITenantChangePublisher>();
        await publisher.PublishAsync(org, "cobro", "updated", resource, default);
        Assert.Equal(new[] { "active", "revoked" }, reply.Tokens.OrderBy(t => t).ToArray());
        revoked.Caller.Verify(c => c.Abort(), Times.Once);
        sender.Verify(s => s.SendCoreAsync("entity.changed", It.IsAny<object?[]>(), It.IsAny<CancellationToken>()), Times.Once);
        reply.Tokens.Clear();
        await publisher.PublishAsync(org, "cobro", "updated", resource, default);
        Assert.Equal(new[] { "active" }, reply.Tokens);
        await eligible.Hub.OnDisconnectedAsync(null);
        reply.Tokens.Clear();
        await publisher.PublishAsync(org, "cobro", "updated", resource, default);
        Assert.Empty(reply.Tokens);
        sender.Verify(s => s.SendCoreAsync("entity.changed", It.IsAny<object?[]>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
