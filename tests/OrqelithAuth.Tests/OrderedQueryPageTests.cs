using OrqelithCommon.Helpers;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithAuth.Tests;

public sealed class OrderedQueryPageTests
{
    [Fact]
    public void ComposesStableBoundedPageWithoutChangingOriginalQuery()
    {
        var source = new[] { 5, 2, 4, 1, 3 }.AsQueryable().OrderBy(x => x);
        Assert.Equal(new[] { 3, 4 }, OrderedQueryPage.SelectPage(source, 2, 2).ToArray());
        Assert.Equal(5, source.Count());
        Assert.Empty(OrderedQueryPage.SelectPage(source, 4, 2));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 101)]
    public void RejectsInvalidPageBounds(int page, int size)
    {
        var source = new[] { 1 }.AsQueryable().OrderBy(x => x);
        Assert.Throws<BusinessException>(() => OrderedQueryPage.SelectPage(source, page, size));
    }
}
