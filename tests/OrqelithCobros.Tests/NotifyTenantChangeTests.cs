using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using OrqelithCommon.Dto;
using OrqelithCommon.Realtime;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class NotifyTenantChangeTests
{
    private sealed record Envelope(Guid Id) : IResourceResponseEnvelope
    {
        public bool TryGetResourceId(out Guid id)
        {
            id = Id;
            return Id != Guid.Empty;
        }
    }

    [Theory]
    [InlineData(201, false, false, true)]
    [InlineData(400, false, false, false)]
    [InlineData(201, true, false, false)]
    [InlineData(201, false, true, false)]
    public async Task OnlySuccessfulCompletedActionPublishes(int status, bool canceled, bool exception, bool expected)
    {
        var tenant = Guid.NewGuid();
        var id = Guid.NewGuid();
        var publisher = new Mock<ITenantChangePublisher>();
        publisher.Setup(p => p.PublishAsync(tenant, "cobro", "created", id, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(publisher.Object);
        using var provider = services.BuildServiceProvider();
        var http = new DefaultHttpContext { RequestServices = provider, User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("org_id", tenant.ToString()) }, "test")) };
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor());
        var filters = new List<IFilterMetadata>();
        var controller = new object();
        var executing = new ActionExecutingContext(action, filters, new Dictionary<string, object?>(), controller);
        var executed = new ActionExecutedContext(action, filters, controller)
        {
            Result = new ObjectResult(new Envelope(id)) { StatusCode = status },
            Canceled = canceled,
            Exception = exception ? new InvalidOperationException("Synthetic failure") : null
        };
        await new NotifyTenantChangeAttribute("cobro", "created").OnActionExecutionAsync(executing, () => Task.FromResult(executed));
        publisher.Verify(p => p.PublishAsync(tenant, "cobro", "created", id, It.IsAny<CancellationToken>()), expected ? Times.Once() : Times.Never());
    }
}
