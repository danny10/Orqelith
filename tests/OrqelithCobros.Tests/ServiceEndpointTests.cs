using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class ServiceEndpointTests
{
    [Theory]
    [InlineData("https://service.example/", false, false)]
    [InlineData("http://localhost:5101/", true, false)]
    [InlineData("http://127.0.0.1:5101/", true, false)]
    [InlineData("http://auth:8080/", true, true)]
    public void ApprovedEndpointsRemainAvailable(string url, bool development, bool docker) =>
        Assert.Equal(new Uri(url), ServiceEndpoint.Validate(url, development, docker, "auth", "Auth:BaseUrl"));

    [Theory]
    [InlineData("http://auth:8080/", false, true)]
    [InlineData("http://auth:8080/", true, false)]
    [InlineData("http://auth:8081/", true, true)]
    [InlineData("http://auth.example:8080/", true, true)]
    [InlineData("http://127.0.0.1:5101/", false, false)]
    [InlineData("https://user:secret@service.example/", false, false)]
    [InlineData("https://service.example/?secret=x", false, false)]
    [InlineData("https://service.example/#fragment", false, false)]
    [InlineData("file:///etc/passwd", true, true)]
    [InlineData("/relative", true, true)]
    public void UnexpectedEndpointsAreRejected(string url, bool development, bool docker) =>
        Assert.Throws<InvalidOperationException>(() => ServiceEndpoint.Validate(url, development, docker, "auth", "Auth:BaseUrl"));
}
