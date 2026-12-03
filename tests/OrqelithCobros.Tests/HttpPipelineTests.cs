using System.Net;
using System.Text.Json;
using Orqelith.Tests.Shared;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class HttpPipelineTests
{
    [Fact]
    public async Task ActualControllerRouteRejectsAnonymousAndMissingPermissionBeforeDataAccess()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithCobros.Modules.Cobros.Controllers.CobrosController), remote: true);
        using var anonymous = await host.SendAsync(HttpMethod.Post, "/api/cobros/listar", body: new
        {
            pagina = 1,
            tamanoPagina = 20
        });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var forbidden = await host.SendAsync(HttpMethod.Post, "/api/cobros/listar", host.Token(permission: null), new
        {
            pagina = 1,
            tamanoPagina = 20
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var success = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token());
        Assert.Equal(HttpStatusCode.NoContent, success.StatusCode);
        using var noTenant = await host.SendAsync(HttpMethod.Get, "/test/protected", host.Token(includeTenant: false));
        Assert.Equal(HttpStatusCode.Forbidden, noTenant.StatusCode);
    }

    [Fact]
    public async Task MiddlewareReturnsProblemDetailsAndRateLimit()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithCobros.Modules.Cobros.Controllers.CobrosController), remote: true, permitLimit: 2);
        using var conflict = await host.SendAsync(HttpMethod.Get, "/test/conflict", host.Token());
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var problem = JsonDocument.Parse(await conflict.Content.ReadAsStringAsync());
        Assert.Equal(409, problem.RootElement.GetProperty("status").GetInt32());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
        using var publicResponse = await host.SendAsync(HttpMethod.Get, "/test/public");
        Assert.Equal(HttpStatusCode.OK, publicResponse.StatusCode);
        using var rejected = await host.SendAsync(HttpMethod.Get, "/test/public");
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
    }
}
