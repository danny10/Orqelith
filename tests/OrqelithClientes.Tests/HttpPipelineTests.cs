using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using OrqelithClientes.Modules.Personas.Dto;
using OrqelithClientes.Modules.Personas.Services;
using OrqelithCommon.Dto;
using OrqelithCommon.Constants;
using OrqelithCommon.Security;
using System.Text.Json;
using Orqelith.Tests.Shared;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class HttpPipelineTests
{
    [Fact]
    public async Task ActualControllerRouteRejectsAnonymousAndMissingPermissionBeforeDataAccess()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithClientes.Modules.Personas.Controllers.PersonasController), remote: true);
        using var anonymous = await host.SendAsync(HttpMethod.Post, "/api/personas/listar", body: new
        {
            pagina = 1,
            tamanoPagina = 20
        });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        using var forbidden = await host.SendAsync(HttpMethod.Post, "/api/personas/listar", host.Token(permission: null), new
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

    [Theory]
    [InlineData(Roles.AdministradorGlobal, true, true, HttpStatusCode.OK)]
    [InlineData(Roles.AdministradorEmpresa, true, true, HttpStatusCode.OK)]
    [InlineData(Roles.AdministradorEmpresa, false, true, HttpStatusCode.Forbidden)]
    [InlineData(Roles.AdministradorGlobal, true, false, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Operador, true, true, HttpStatusCode.Forbidden)]
    [InlineData(Roles.Consulta, true, true, HttpStatusCode.Forbidden)]
    public async Task CustomerReadRequiresRolePermissionAndTenant(string role, bool grant, bool tenant, HttpStatusCode expected)
    {
        var service = new Mock<IPersonaService>(MockBehavior.Strict);
        service.Setup(x => x.PageAsync(It.IsAny<PersonasListRequestDto>(), It.IsAny<Guid>(), true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PagedResponseDto<PersonaResponseDto>.Create(1, 20, 0, Array.Empty<PersonaResponseDto>()));
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithClientes.Modules.Personas.Controllers.PersonasController),
            remote: true, configure: services => services.AddSingleton(service.Object));
        using var response = await host.SendAsync(HttpMethod.Post, "/api/personas/listar",
            host.Token(permission: grant ? Permissions.ClientesRead : null, includeTenant: tenant, role: role, privilegedMfa: true),
            new
            {
                pagina = 1,
                tamanoPagina = 20
            });
        Assert.Equal(expected, response.StatusCode);
        service.Verify(x => x.PageAsync(It.IsAny<PersonasListRequestDto>(), It.IsAny<Guid>(), true, It.IsAny<CancellationToken>()),
            expected == HttpStatusCode.OK ? Times.Once() : Times.Never());
        service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("/api/personas/listar", "Operador")]
    [InlineData("/api/personas/listar", "Consulta")]
    [InlineData("/api/personas/buscar", "Operador")]
    [InlineData("/api/personas/buscar", "Consulta")]
    [InlineData("/api/empresas/listar", "Operador")]
    [InlineData("/api/empresas/listar", "Consulta")]
    [InlineData("/api/empresas/buscar", "Operador")]
    [InlineData("/api/empresas/buscar", "Consulta")]
    public async Task NonAdministratorWithLegacyCustomerClaimIsStillForbidden(string path, string role)
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithClientes.Modules.Personas.Controllers.PersonasController), remote: true);
        using var response = await host.SendAsync(HttpMethod.Post, path,
            host.Token(permission: OrqelithCommon.Security.Permissions.ClientesRead, role: role),
            new
            {
                pagina = 1,
                tamanoPagina = 20
            });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task MiddlewareReturnsProblemDetailsAndRateLimit()
    {
        await using var host = await IsolatedHttpHost.StartAsync(typeof(OrqelithClientes.Modules.Personas.Controllers.PersonasController), remote: true, permitLimit: 2);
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
