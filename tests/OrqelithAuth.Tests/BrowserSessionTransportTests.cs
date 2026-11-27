using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using OrqelithAuth.Modules.Auth.Controllers;
using OrqelithCommon.Dto;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using OrqelithAuth.Modules.Auth.Dto;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class BrowserSessionTransportTests
{
    private static BrowserSessionTransport Transport(string environment = "Production")
    {
        var host = new Mock<IHostEnvironment>();
        host.SetupGet(x => x.EnvironmentName).Returns(environment);
        return new BrowserSessionTransport(host.Object, new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["BrowserSession:AllowedOrigins:0"] = "https://app.example.test" }).Build());
    }
    private static DefaultHttpContext Request(string handle, string origin = "https://app.example.test", string site = "same-origin")
    {
        var http = new DefaultHttpContext();
        http.Request.Scheme = "https";
        http.Request.Headers[BrowserSessionTransport.HandleHeader] = handle;
        http.Request.Headers["Origin"] = origin;
        http.Request.Headers["Sec-Fetch-Site"] = site;
        return http;
    }
    [Fact]
    public void BrowserCookie_IsSecureHttpOnlyAndNotInJson()
    {
        var transport = Transport();
        var handle = Guid.NewGuid().ToString("N");
        var http = Request(handle);
        Assert.Equal(handle, transport.ReadHandle(http));
        var result = transport.Write(http, handle, new AuthResponseDto(Guid.NewGuid(), "user@example.test", "jwt",
            DateTimeOffset.UtcNow.AddMinutes(15), "opaque-refresh", new[] { "Operador" }));
        Assert.Equal(string.Empty, result.RefreshToken);
        var cookie = http.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("__Host-OrqelithRefresh-" + handle, cookie);
        Assert.Contains("httponly", cookie.ToLowerInvariant());
        Assert.Contains("secure", cookie.ToLowerInvariant());
        Assert.Contains("samesite=strict", cookie.ToLowerInvariant());
        Assert.Contains("path=/", cookie.ToLowerInvariant());
        Assert.Equal("no-store", http.Response.Headers["Cache-Control"].ToString());
    }
    [Fact]
    public void RejectsCrossSiteAndMissingHeaderInProduction()
    {
        var transport = Transport();
        var handle = Guid.NewGuid().ToString("N");
        Assert.Throws<ForbiddenAppException>(() => transport.ReadHandle(Request(handle, "https://evil.example.test", "cross-site")));
        Assert.Throws<ForbiddenAppException>(() => transport.ReadHandle(Request(handle, "https://evil.example.test")));
        Assert.Throws<ForbiddenAppException>(() => transport.ReadHandle(new DefaultHttpContext()));
        Assert.Throws<ForbiddenAppException>(() => transport.ReadHandle(Request("invalid")));
        var http = Request(handle);
        http.Request.Scheme = "http";
        Assert.Throws<ForbiddenAppException>(() => transport.ReadHandle(http));
        Assert.Throws<UnauthorizedAppException>(() => transport.RequireRefresh(Request(handle), handle));
    }
    [Fact]
    public void NativeBodyTransport_IsDevelopmentOnlyAndCannotBeUsedByBrowser()
    {
        var dev = Transport("Development");
        Assert.Null(dev.ReadHandle(new DefaultHttpContext()));
        var browser = Request(Guid.NewGuid().ToString("N"));
        browser.Request.Headers.Remove(BrowserSessionTransport.HandleHeader);
        Assert.Throws<ForbiddenAppException>(() => dev.ReadHandle(browser));
    }
    [Fact]
    public void CookieSelection_DoesNotReadAnotherTabCredential()
    {
        var first = Guid.NewGuid().ToString("N");
        var other = Guid.NewGuid().ToString("N");
        var transport = Transport();
        var http = Request(first);
        http.Request.Headers["Cookie"] = "__Host-OrqelithRefresh-" + other + "=other-token";
        Assert.Throws<UnauthorizedAppException>(() => transport.RequireRefresh(http, first));
    }
    [Fact]
    public async Task BrowserRefresh_EmptyJsonUsesOnlyCookieAndRotates()
    {
        var handle = Guid.NewGuid().ToString("N");
        var http = Request(handle);
        http.Request.Headers["Cookie"] = "__Host-OrqelithRefresh-" + handle + "=old-cookie";
        var dto = JsonSerializer.Deserialize<RefreshTokenDto>("{}")!;
        Assert.True(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
        var service = new Mock<IAuthService>();
        service.Setup(x => x.RefreshAsync(It.Is<RefreshTokenDto>(d => d.RefreshToken == "old-cookie")))
            .ReturnsAsync(new AuthResponseDto(Guid.NewGuid(), "test@example.test", "jwt", DateTimeOffset.UtcNow.AddMinutes(15), "new-cookie", new[] { "Operador" }));
        var controller = new AuthController(service.Object, Transport()) { ControllerContext = new ControllerContext { HttpContext = http } };
        var result = await controller.Refresh(dto);
        var response = Assert.IsType<ApiResponseDto<AuthResponseDto>>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Empty(response.Data!.RefreshToken);
        Assert.Contains("new-cookie", http.Response.Headers["Set-Cookie"].ToString());
        service.Verify(x => x.RefreshAsync(It.IsAny<RefreshTokenDto>()), Times.Once);
    }

    [Fact]
    public void LoginProof_IsIndependentHttpOnlyCookie_AndClearedOnLogout()
    {
        var transport = Transport();
        var handle = Guid.NewGuid().ToString("N");
        var http = Request(handle);
        transport.StartBrowserSession(http, handle);
        var cookie = http.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("__Host-OrqelithRefreshProof-" + handle, cookie);
        Assert.Contains("httponly", cookie.ToLowerInvariant());
        Assert.Contains("secure", cookie.ToLowerInvariant());
        Assert.Contains("samesite=strict", cookie.ToLowerInvariant());
        var next = Request(handle);
        transport.Clear(next, handle);
        Assert.Contains("__Host-OrqelithRefreshProof-" + handle, next.Response.Headers["Set-Cookie"].ToString());
    }

    [Fact]
    public async Task BrowserRefresh_RequiresProofForRecovery_AndIgnoresJsonMetadata()
    {
        var handle = Guid.NewGuid().ToString("N");
        var nonce = Guid.NewGuid().ToString("N");
        var proof = new string('A', 64);
        var http = Request(handle);
        http.Request.Headers[BrowserSessionTransport.AttemptHeader] = nonce;
        http.Request.Headers["Cookie"] = "__Host-OrqelithRefresh-" + handle + "=old-cookie; __Host-OrqelithRefreshProof-" + handle + "=" + proof;
        var dto = JsonSerializer.Deserialize<RefreshTokenDto>("{\"BrowserAttempt\":{\"Handle\":\"forged\",\"Nonce\":\"forged\",\"Proof\":\"forged\"}}")!;
        Assert.Null(dto.BrowserAttempt);
        var service = new Mock<IAuthService>();
        service.Setup(x => x.RefreshAsync(It.Is<RefreshTokenDto>(d => d.RefreshToken == "old-cookie" &&
            d.BrowserAttempt != null && d.BrowserAttempt.Handle == handle && d.BrowserAttempt.Nonce == nonce && d.BrowserAttempt.Proof == proof)))
            .ReturnsAsync(new AuthResponseDto(Guid.NewGuid(), "test@example.test", "jwt", DateTimeOffset.UtcNow.AddMinutes(15), "new-cookie", new[] { "Operador" }));
        var controller = new AuthController(service.Object, Transport()) { ControllerContext = new ControllerContext { HttpContext = http } };
        var result = await controller.Refresh(dto);
        Assert.IsType<OkObjectResult>(result.Result);
        var missing = Request(handle);
        missing.Request.Headers[BrowserSessionTransport.AttemptHeader] = nonce;
        missing.Request.Headers["Cookie"] = "__Host-OrqelithRefresh-" + handle + "=old-cookie";
        controller.ControllerContext = new ControllerContext { HttpContext = missing };
        Assert.Equal(401, Assert.IsAssignableFrom<ObjectResult>((await controller.Refresh(new RefreshTokenDto())).Result).StatusCode);
        service.Verify(x => x.RefreshAsync(It.IsAny<RefreshTokenDto>()), Times.Once);
    }

    [Fact]
    public async Task BrowserRefresh_BodyCannotReplaceMissingCookie()
    {
        var handle = Guid.NewGuid().ToString("N");
        var http = Request(handle);
        var service = new Mock<IAuthService>();
        var controller = new AuthController(service.Object, Transport()) { ControllerContext = new ControllerContext { HttpContext = http } };
        var result = await controller.Refresh(new RefreshTokenDto { RefreshToken = "forged-body" });
        Assert.Equal(401, Assert.IsAssignableFrom<ObjectResult>(result.Result).StatusCode);
        Assert.Contains("expires=", http.Response.Headers["Set-Cookie"].ToString().ToLowerInvariant());
        service.Verify(x => x.RefreshAsync(It.IsAny<RefreshTokenDto>()), Times.Never);
    }
    [Fact]
    public async Task BrowserRefresh_ExpiredOrReusedCookieIsRejectedAndCleared()
    {
        var handle = Guid.NewGuid().ToString("N");
        var http = Request(handle);
        http.Request.Headers["Cookie"] = "__Host-OrqelithRefresh-" + handle + "=expired-cookie";
        var service = new Mock<IAuthService>();
        service.Setup(x => x.RefreshAsync(It.Is<RefreshTokenDto>(d => d.RefreshToken == "expired-cookie")))
            .ThrowsAsync(new OrqelithCommon.Exceptions.UnauthorizedAppException("Refresh token inválido o vencido."));
        var controller = new AuthController(service.Object, Transport()) { ControllerContext = new ControllerContext { HttpContext = http } };
        var result = await controller.Refresh(new RefreshTokenDto());
        Assert.Equal(401, Assert.IsAssignableFrom<ObjectResult>(result.Result).StatusCode);
        var cookie = http.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("expires=", cookie.ToLowerInvariant());
        Assert.DoesNotContain("expired-cookie", cookie);
        service.Verify(x => x.RefreshAsync(It.IsAny<RefreshTokenDto>()), Times.Once);
    }

}
