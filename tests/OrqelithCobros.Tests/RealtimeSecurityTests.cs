using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Constants;
using OrqelithCommon.Realtime;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class RealtimeSecurityTests
{
    [Theory]
    [InlineData("/hubs/tenant", "Bearer header-token", "?access_token=query-token", "header-token")]
    [InlineData("/hubs/tenant", null, "?access_token=query-token", "query-token")]
    [InlineData("/hubs/tenant/negotiate", null, "?access_token=query-token", "query-token")]
    [InlineData("/api/cobros", null, "?access_token=query-token", null)]
    [InlineData("/hubs/tenant/other", null, "?access_token=query-token", null)]
    [InlineData("/hubs/tenant", null, "?access_token=a&access_token=b", null)]
    public async Task AuthenticationAndRemoteValidationSelectTheSameCredential(string path, string? header, string query, string? expected)
    {
        var http = new DefaultHttpContext();
        http.Request.Path = path;
        if (header is not null)
            http.Request.Headers.Authorization = header;
        http.Request.QueryString = new QueryString(query);
        var context = new MessageReceivedContext(http,
            new AuthenticationScheme(JwtBearerDefaults.AuthenticationScheme, null, typeof(JwtBearerHandler)),
            new JwtBearerOptions());
        await RealtimeTokenReader.OnMessageReceived(context);
        Assert.Equal(expected, context.Token);
        Assert.Equal(expected, RealtimeTokenReader.Read(http.Request));
    }

    [Fact]
    public void FinancialEventsRequirePermissionAndOwnerOrAdministrator()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        ClaimsPrincipal Principal(Guid id, string role, string permission) => new(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Role, role),
            new Claim(Permissions.ClaimType, permission)
        }, "test"));
        Assert.True(RealtimeServiceSettings.CanReceiveResource(Principal(owner, Roles.Operador, Permissions.CobrosRead), "cobro", owner));
        Assert.False(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.Operador, Permissions.CobrosRead), "cobro", owner));
        Assert.False(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.Consulta, Permissions.PagosRead), "pago", owner));
        Assert.True(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.AdministradorEmpresa, Permissions.PagosRead), "pago", owner));
        Assert.True(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.AdministradorGlobal, Permissions.CobrosRead), "cobro", owner));
        Assert.False(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.AdministradorEmpresa, Permissions.PagosRead), "cobro", owner));
        Assert.False(RealtimeServiceSettings.CanReceiveResource(Principal(owner, Roles.Operador, Permissions.CobrosRead), "cobro", null));
        Assert.False(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.AdministradorGlobal, Permissions.CobrosRead), "cobro", null));
        Assert.False(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.Operador, Permissions.ClientesRead), "persona", null));
        Assert.False(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.Consulta, Permissions.ClientesRead), "persona", null));
        Assert.True(RealtimeServiceSettings.CanReceiveResource(Principal(other, Roles.AdministradorEmpresa, Permissions.ClientesRead), "persona", null));
    }
}
