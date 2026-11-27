using System.Net;
using System.Security.Claims;
using OrqelithCommon.Constants;
using System.Net.Http;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class RemoteModuleAdmissionTests
{
    private sealed class Handler(HttpStatusCode status) : HttpMessageHandler
    {
        public int Calls
        {
            get; private set;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("/api/modulos/admision/clientes", request.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("test-token", request.Headers.Authorization?.Parameter);
            return Task.FromResult(new HttpResponseMessage(status));
        }
    }
    private sealed class BranchHandler(HttpStatusCode status, Guid branch) : HttpMessageHandler
    {
        public int Calls
        {
            get; private set;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"/api/estructura/sucursales/{branch:D}/asignaciones/propia", request.RequestUri!.AbsolutePath);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("test-token", request.Headers.Authorization?.Parameter);
            return Task.FromResult(new HttpResponseMessage(status));
        }
    }
    private sealed class Factory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name)
        {
            Assert.Equal("orqelith-auth-sessions", name);
            return client;
        }
    }
    private static HttpContextAccessor Context()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Authorization = "Bearer test-token";
        return new HttpContextAccessor { HttpContext = context };
    }

    [Fact]
    public async Task SuccessfulAdmission_RequiresExplicitNoContent()
    {
        using var handler = new Handler(HttpStatusCode.NoContent);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await new RemoteModuleAdmission(Context(), new Factory(client)).RequireNewOperationAsync(BusinessModules.Clientes);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.Conflict, typeof(ConflictException))]
    [InlineData(HttpStatusCode.Unauthorized, typeof(UnauthorizedAppException))]
    [InlineData(HttpStatusCode.Forbidden, typeof(ForbiddenAppException))]
    [InlineData(HttpStatusCode.OK, typeof(DependencyException))]
    [InlineData(HttpStatusCode.NotFound, typeof(DependencyException))]
    [InlineData(HttpStatusCode.ServiceUnavailable, typeof(DependencyException))]
    public async Task AnyOtherStatus_IsFailClosed(HttpStatusCode status, Type exception)
    {
        using var handler = new Handler(status);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await Assert.ThrowsAsync(exception, () => new RemoteModuleAdmission(Context(), new Factory(client))
            .RequireNewOperationAsync(BusinessModules.Clientes));
        Assert.Equal(1, handler.Calls);
    }
    private static HttpContextAccessor BranchContext(string role = Roles.Operador)
    {
        var accessor = Context();
        accessor.HttpContext!.User = new ClaimsPrincipal(new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.Role, role),
new Claim("org_id", Guid.NewGuid().ToString()),
            new Claim("ctx", Guid.NewGuid().ToString())
}, "test"));
        return accessor;
    }

    [Fact]
    public async Task BranchScope_RequiresExplicitNoContent()
    {
        var branch = Guid.NewGuid();
        using var handler = new BranchHandler(HttpStatusCode.NoContent, branch);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await new RemoteBranchAssignmentScope(BranchContext(), new Factory(client)).RequireAssignmentAsync(branch);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, typeof(UnauthorizedAppException))]
    [InlineData(HttpStatusCode.Forbidden, typeof(ForbiddenAppException))]
    [InlineData(HttpStatusCode.OK, typeof(DependencyException))]
    [InlineData(HttpStatusCode.ServiceUnavailable, typeof(DependencyException))]
    public async Task BranchScope_OtherResponsesDeny(HttpStatusCode status, Type exception)
    {
        var branch = Guid.NewGuid();
        using var handler = new BranchHandler(status, branch);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await Assert.ThrowsAsync(exception, () => new RemoteBranchAssignmentScope(BranchContext(), new Factory(client)).RequireAssignmentAsync(branch));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task BranchScope_DoesNotGrantImplicitAdminBypassOrEmptyId()
    {
        var branch = Guid.NewGuid();
        using var handler = new BranchHandler(HttpStatusCode.NoContent, branch);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await Assert.ThrowsAsync<ForbiddenAppException>(() => new RemoteBranchAssignmentScope(BranchContext(Roles.AdministradorEmpresa), new Factory(client)).RequireAssignmentAsync(branch));
        await Assert.ThrowsAsync<ForbiddenAppException>(() => new RemoteBranchAssignmentScope(BranchContext(), new Factory(client)).RequireAssignmentAsync(Guid.Empty));
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => new RemoteBranchAssignmentScope(Context(), new Factory(client)).RequireAssignmentAsync(branch));
        Assert.Equal(0, handler.Calls);
    }
}
