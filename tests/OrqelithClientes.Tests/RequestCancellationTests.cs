using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using OrqelithCommon.Middlewares;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class RequestCancellationTests
{
    [Fact]
    public async Task AbortedRequest_DoesNotWriteProblemDetails()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var context = new DefaultHttpContext
        {
            RequestAborted = source.Token
        };
        await using var response = new MemoryStream();
        context.Response.Body = response;
        var middleware = new ExceptionHandlingMiddleware(
            _ => Task.FromCanceled(source.Token), NullLogger<ExceptionHandlingMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        Assert.Equal(0L, response.Length);
    }

    [Fact]
    public async Task IndependentCancellation_RemainsAnInternalError()
    {
        using var request = new CancellationTokenSource();
        using var dependency = new CancellationTokenSource();
        dependency.Cancel();
        using var services = new ServiceCollection().BuildServiceProvider();
        var context = new DefaultHttpContext
        {
            RequestAborted = request.Token,
            RequestServices = services
        };
        await using var response = new MemoryStream();
        context.Response.Body = response;
        var middleware = new ExceptionHandlingMiddleware(
            _ => Task.FromCanceled(dependency.Token), NullLogger<ExceptionHandlingMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.True(response.Length > 0);
    }
}
