using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace OrqelithCommon.Realtime;

/// <summary>
/// Executes only after the MVC action has returned successfully. Actions commit their DbContext
/// transactions BEFORE returning; on exception or cancelled actions no event is published.
/// One shared filter avoids repeating hub infrastructure in controllers or repositories.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class NotifyTenantChangeAttribute : Attribute, IAsyncActionFilter
{
    private readonly string _resource;
    private readonly string _action;
    private readonly string? _routeId;
    public NotifyTenantChangeAttribute(string resource, string action, string? routeId = null)
    {
        _resource = resource;
        _action = action;
        _routeId = routeId;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var executed = await next();
        if (executed.Canceled || executed.Exception is not null ||
            executed.Result is not ObjectResult and not NoContentResult)
            return;
        if (executed.Result is ObjectResult obj && (obj.StatusCode ?? 200) >= 400)
            return;
        if (executed.Result is StatusCodeResult status && status.StatusCode >= 400)
            return;
        if (!Guid.TryParse(context.HttpContext.User.FindFirst("org_id")?.Value, out var orgId) ||
            orgId == Guid.Empty)
            return;
        Guid resourceId;
        if (_routeId is not null)
        {
            if (!Guid.TryParse(context.RouteData.Values[_routeId]?.ToString(), out resourceId))
                return;
        }
        else
        {
            var response = (executed.Result as ObjectResult)?.Value;
            var data = response?.GetType().GetProperty("Data")?.GetValue(response);
            var id = data?.GetType().GetProperty("Id")?.GetValue(data);
            if (id is not Guid guid || guid == Guid.Empty)
                return;
            resourceId = guid;
        }
        try
        {
            await context.HttpContext.RequestServices.GetRequiredService<ITenantChangePublisher>()
                .PublishAsync(orgId, _resource, _action, resourceId, context.HttpContext.RequestAborted);
        }
        catch (Exception ex)
        {
            // A failed WebSocket notification must never turn a committed DB operation into HTTP 500.
            context.HttpContext.RequestServices.GetRequiredService<ILogger<NotifyTenantChangeAttribute>>()
                .LogWarning(ex, "Fallo no fatal al publicar un evento SignalR.");
        }
    }
}
