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
    private sealed class Handler(HttpStatusCode status, string expectedPath = "/api/modulos/admision/clientes") : HttpMessageHandler
    {
        public int Calls
        {
            get; private set;
        }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal(expectedPath, request.RequestUri!.AbsolutePath);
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
        await new RemoteModuleAdmission(Context(), new Factory(client), new HashSet<string>(StringComparer.Ordinal) { BusinessModules.Clientes }).RequireNewOperationAsync(BusinessModules.Clientes);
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
        await Assert.ThrowsAsync(exception, () => new RemoteModuleAdmission(Context(), new Factory(client), new HashSet<string>(StringComparer.Ordinal) { BusinessModules.Clientes })
            .RequireNewOperationAsync(BusinessModules.Clientes));
        Assert.Equal(1, handler.Calls);
    }
    [Theory]
    [InlineData(BusinessModules.Cobros)]
    [InlineData(BusinessModules.Pagos)]
    [InlineData(BusinessModules.Flujos)]
    [InlineData("../session/validate")]
    [InlineData("CLIENTES")]
    public async Task ModuleOutsideConfiguredAdmissionIsRejectedWithoutRemoteCall(string module)
    {
        using var handler = new Handler(HttpStatusCode.NoContent);
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        var admission = new RemoteModuleAdmission(Context(), new Factory(client),
            new HashSet<string>(StringComparer.Ordinal) { BusinessModules.Clientes });
        await Assert.ThrowsAsync<InvalidOperationException>(() => admission.RequireNewOperationAsync(module));
        Assert.Equal(0, handler.Calls);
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

    [Theory]
    [InlineData(Roles.Operador)]
    [InlineData(Roles.Consulta)]
    public async Task BranchScope_RequiresExplicitNoContent(string role)
    {
        var branch = Guid.NewGuid();
        using var handler = new Handler(HttpStatusCode.NoContent, $"/api/estructura/sucursales/{branch:D}/asignaciones/propia");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await new RemoteBranchAssignmentScope(BranchContext(role), new Factory(client)).RequireAssignmentAsync(branch);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, typeof(UnauthorizedAppException))]
    [InlineData(HttpStatusCode.Forbidden, typeof(ForbiddenAppException))]
    [InlineData(HttpStatusCode.OK, typeof(DependencyException))]
    [InlineData(HttpStatusCode.ServiceUnavailable, typeof(DependencyException))]
    [InlineData(HttpStatusCode.InternalServerError, typeof(DependencyException))]
    public async Task BranchScope_OtherResponsesDeny(HttpStatusCode status, Type exception)
    {
        var branch = Guid.NewGuid();
        using var handler = new Handler(status, $"/api/estructura/sucursales/{branch:D}/asignaciones/propia");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await Assert.ThrowsAsync(exception, () => new RemoteBranchAssignmentScope(BranchContext(), new Factory(client)).RequireAssignmentAsync(branch));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task BranchScope_DoesNotGrantImplicitAdminBypassOrEmptyId()
    {
        var branch = Guid.NewGuid();
        using var handler = new Handler(HttpStatusCode.NoContent, $"/api/estructura/sucursales/{branch:D}/asignaciones/propia");
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://auth.example/") };
        await Assert.ThrowsAsync<ForbiddenAppException>(() => new RemoteBranchAssignmentScope(BranchContext(Roles.AdministradorEmpresa), new Factory(client)).RequireAssignmentAsync(branch));
        await Assert.ThrowsAsync<ForbiddenAppException>(() => new RemoteBranchAssignmentScope(BranchContext(), new Factory(client)).RequireAssignmentAsync(Guid.Empty));
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => new RemoteBranchAssignmentScope(Context(), new Factory(client)).RequireAssignmentAsync(branch));
        Assert.Equal(0, handler.Calls);
    }
}
