using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Orqelith.Tests.Shared;
using OrqelithClientes.Modules.Personas.Controllers;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class SignalRSessionIntegrationTests
{
    [Fact]
    public async Task RealSocketsOnlyReceiveTheirTenantEventsAndRevokedSocketIsClosed()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var ct = deadline.Token;
        await using var host = await IsolatedHttpHost.StartAsync(typeof(PersonasController), remote: true, realtimeService: "Clientes");
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();
        using var a = new SocketFrames();
        using var b = new SocketFrames();
        await a.ConnectAsync(host, orgA, ct);
        await b.ConnectAsync(host, orgB, ct);
        // Invocation completion proves OnConnectedAsync has run on each real hub connection.
        await a.InvokeBarrierAsync("1", ct);
        await b.InvokeBarrierAsync("1", ct);
        var resource = Guid.NewGuid();
        await host.PublishAsync(orgA, "persona", resource, ct);
        var eventMessage = await a.ReadUntilAsync(frame => frame.TryGetProperty("target", out var target) && target.GetString() == "entity.changed", ct);
        Assert.Equal(resource, eventMessage.GetProperty("arguments")[0].GetProperty("id").GetGuid());
        // Publish completed before this invocation. An incorrectly broadcast event would precede the completion.
        await b.InvokeBarrierAsync("2", ct);
        host.AuthReply.Status = HttpStatusCode.Unauthorized;
        await host.PublishAsync(orgA, "persona", Guid.NewGuid(), ct);
        await a.AssertDisconnectedWithoutEventAsync(ct);
    }

    private sealed class SocketFrames : IDisposable
    {
        private readonly ClientWebSocket _socket = new();
        private readonly List<byte> _buffer = new();
        private readonly Queue<string> _frames = new();

        internal async Task ConnectAsync(IsolatedHttpHost host, Guid organization, CancellationToken ct)
        {
            var token = host.Token(Permissions.ClientesRead, role: Roles.AdministradorEmpresa, organizationId: organization);
            var address = new UriBuilder(host.Client.BaseAddress!) { Scheme = "ws", Path = "/hubs/tenant" };
            _socket.Options.SetRequestHeader("Authorization", "Bearer " + token);
            await _socket.ConnectAsync(address.Uri, ct);
            await SendAsync("{\"protocol\":\"json\",\"version\":1}", ct);
            var handshake = await ReadAsync(ct);
            Assert.NotNull(handshake);
            Assert.False(handshake.Value.TryGetProperty("error", out _));
        }

        private Task SendAsync(string value, CancellationToken ct) =>
            _socket.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(value + "\u001e")), WebSocketMessageType.Text, true, ct);

        internal async Task InvokeBarrierAsync(string invocation, CancellationToken ct)
        {
            await SendAsync(JsonSerializer.Serialize(new
            {
                type = 1,
                invocationId = invocation,
                target = "GetMySessionId",
                arguments = Array.Empty<object>()
            }), ct);
            var completion = await ReadUntilAsync(frame =>
            {
                Assert.False(frame.TryGetProperty("target", out var target) && target.GetString() == "entity.changed", "Unexpected tenant event");
                return frame.TryGetProperty("invocationId", out var id) && id.GetString() == invocation;
            }, ct);
            Assert.False(completion.TryGetProperty("error", out _));
            Assert.True(completion.TryGetProperty("result", out var result) && result.TryGetGuid(out _));
        }

        internal async Task<JsonElement> ReadUntilAsync(Func<JsonElement, bool> predicate, CancellationToken ct)
        {
            while (true)
            {
                var frame = await ReadAsync(ct);
                Assert.True(frame.HasValue, "Socket closed before expected frame");
                if (predicate(frame.Value))
                    return frame.Value;
            }
        }

        private async Task<JsonElement?> ReadAsync(CancellationToken ct)
        {
            while (_frames.Count == 0)
            {
                var bytes = new byte[4096];
                var received = await _socket.ReceiveAsync(new ArraySegment<byte>(bytes), ct);
                if (received.MessageType == WebSocketMessageType.Close)
                    return null;
                for (var i = 0; i < received.Count; i++)
                {
                    if (bytes[i] != 0x1e)
                    {
                        _buffer.Add(bytes[i]);
                        continue;
                    }
                    _frames.Enqueue(Encoding.UTF8.GetString(_buffer.ToArray()));
                    _buffer.Clear();
                }
            }
            using var json = JsonDocument.Parse(_frames.Dequeue());
            return json.RootElement.Clone();
        }

        internal async Task AssertDisconnectedWithoutEventAsync(CancellationToken ct)
        {
            try
            {
                while (await ReadAsync(ct) is { } frame)
                    Assert.False(frame.TryGetProperty("target", out var target) && target.GetString() == "entity.changed", "Revoked connection received event");
            }
            catch (WebSocketException) when (_socket.State is WebSocketState.Aborted or WebSocketState.Closed) { }
        }

        public void Dispose() => _socket.Dispose();
    }
}
