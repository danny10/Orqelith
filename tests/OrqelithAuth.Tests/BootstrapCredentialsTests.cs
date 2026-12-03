using System.Text;
using System.Text.Json;
using OrqelithAuth.Modules.Auth.Services;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class BootstrapCredentialsTests
{
    [Fact]
    public void PreservesUnicodeAndPasswordWhitespace()
    {
        const string password = " Synthetic!Ábc123 ";
        var input = Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new
        {
            Email = " synthetic@example.test ",
            Password = password
        })));
        var result = BootstrapCredentials.Read(new StringReader(input));
        Assert.Equal("synthetic@example.test", result.Email);
        Assert.Equal(password, result.Password);
        Assert.DoesNotContain(password, result.ToString()!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not base64")]
    [InlineData("e30=")]
    public void InvalidInputUsesGenericError(string input)
    {
        var error = Assert.Throws<InvalidOperationException>(() => BootstrapCredentials.Read(new StringReader(input)));
        Assert.Equal("Entrada privada de bootstrap inválida.", error.Message);
    }
}
