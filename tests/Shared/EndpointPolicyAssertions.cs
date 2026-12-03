using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Orqelith.Tests.Shared;

internal static class EndpointPolicyAssertions
{
    internal static void Verify(Assembly assembly)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers().AddApplicationPart(assembly);
        using var provider = services.BuildServiceProvider();
        var actions = provider.GetRequiredService<IActionDescriptorCollectionProvider>().ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>().Where(action => action.ControllerTypeInfo.Assembly == assembly).ToArray();
        Assert.NotEmpty(actions);
        var unclassified = actions.Where(action =>
            !action.MethodInfo.GetCustomAttributes(true).Concat(action.ControllerTypeInfo.GetCustomAttributes(true))
                .Any(attribute => attribute is IAuthorizeData or IAllowAnonymous))
            .Select(action => $"{action.ControllerName}.{action.ActionName}").ToArray();
        Assert.True(unclassified.Length == 0, "Endpoints without explicit authorization metadata: " + string.Join(", ", unclassified));
    }
}
