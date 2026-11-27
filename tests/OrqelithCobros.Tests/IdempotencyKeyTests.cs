using OrqelithCommon.Exceptions;
using OrqelithCommon.Security;
using Xunit;

namespace OrqelithCobros.Tests;

public class IdempotencyKeyTests
{
    [Theory]
    [InlineData("D")]
    [InlineData("N")]
    [InlineData("B")]
    [InlineData("P")]
    [InlineData("X")]
    public void Normalize_EquivalentFormats_ReturnsCanonicalKey(string format)
    {
        var key = Guid.Parse("550e8400-e29b-41d4-a716-446655440000");
        Assert.Equal(key.ToString("D"), IdempotencyKey.Normalize(key.ToString(format)));
    }

    [Fact]
    public void Normalize_UppercaseAndWhitespace_ReturnsCanonicalKey()
    {
        var key = Guid.NewGuid();
        Assert.Equal(key.ToString("D"), IdempotencyKey.Normalize(" " + key.ToString("D").ToUpperInvariant() + " "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public void Normalize_InvalidKeys_ThrowsBusinessException(string? value)
    {
        Assert.Throws<BusinessException>(() => IdempotencyKey.Normalize(value));
    }

    [Fact]
    public void Normalize_ExcessiveLength_ThrowsBusinessException()
    {
        var value = Guid.NewGuid().ToString("D") + new string(' ', 93);
        Assert.Throws<BusinessException>(() => IdempotencyKey.Normalize(value));
    }
}
