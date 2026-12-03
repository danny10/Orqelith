using System.Net;
using System.Net.Sockets;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Moq;
using OrqelithAuth.Modules.Auth.Services;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class SmtpEmailDeliveryTests
{
    [Fact]
    public async Task StalledLocalSmtp_ProducesSanitizedDependencyError()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Mail:Mode"] = "Mailpit",
            ["Mail:Mailpit:Host"] = "127.0.0.1",
            ["Mail:Mailpit:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture)
        }).Build();
        var host = new Mock<IHostEnvironment>();
        host.SetupGet(x => x.EnvironmentName).Returns(Environments.Development);
        var services = new ServiceCollection();
        services.AddOptions<SecurityMailOptions>().Bind(config.GetSection("Mail"));
        using var provider = services.BuildServiceProvider();
        var delivery = new SmtpEmailDelivery(provider.GetRequiredService<IOptionsMonitor<SecurityMailOptions>>(), host.Object);
        var sending = delivery.SendAsync("recipient@example.test", "test", "synthetic token");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var accepted = await listener.AcceptTcpClientAsync(deadline.Token);
        // No SMTP greeting: the asynchronous operation must terminate by its own cancellation deadline.
        var error = await Assert.ThrowsAsync<DependencyException>(() => sending.WaitAsync(deadline.Token));
        Assert.Equal("No fue posible entregar el correo de seguridad.", error.Message);
    }

    [Theory]
    [InlineData("Mailpit", "Production", 1025)]
    [InlineData("Unknown", "Development", 1025)]
    [InlineData("Mailpit", "Development", 0)]
    public async Task InvalidConfigurationFailsBeforeSending(string mode, string environment, int port)
    {
        var options = new Mock<IOptionsMonitor<SecurityMailOptions>>();
        options.SetupGet(x => x.CurrentValue).Returns(new SecurityMailOptions
        {
            Mode = mode,
            Mailpit = new MailProfileOptions { Port = port }
        });
        var host = new Mock<IHostEnvironment>();
        host.SetupGet(x => x.EnvironmentName).Returns(environment);
        var delivery = new SmtpEmailDelivery(options.Object, host.Object);
        await Assert.ThrowsAsync<DependencyException>(() => delivery.SendAsync("recipient@example.test", "test", "body"));
    }
}
