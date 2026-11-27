using System;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithClientes.Tests;

public sealed class ListRequestRulesTests
{
    [Fact]
    public void DefaultsToFirstPageWithTwentyRecords()
    {
        var request = new ListRequestDto();
        Assert.Equal(1, request.Pagina);
        Assert.Equal(20, request.TamanoPagina);
        var (field, ascending) = ListRules.Validate(request, "fechacreacionutc", "fechaCreacionUtc", "nombres");
        Assert.Equal("fechacreacionutc", field);
        Assert.False(ascending);
    }

    [Theory]
    [InlineData("createdAt")]
    [InlineData("FECHA_CREACION_UTC; DROP TABLE X")]
    public void RejectsUnapprovedSortFields(string field)
    {
        var request = new ListRequestDto { OrdenCampo = field };
        Assert.Throws<BusinessException>(() => ListRules.Validate(request, "nombres", "nombres"));
    }

    [Theory]
    [InlineData("asc", true)]
    [InlineData("DESC", false)]
    public void SupportsAllowlistedSortDirections(string direction, bool expected)
    {
        var (_, ascending) = ListRules.Validate(new ListRequestDto
        {
            OrdenCampo = "nombres",
            OrdenDireccion = direction
        },
            "nombres", "nombres");
        Assert.Equal(expected, ascending);
    }

    [Fact]
    public void RejectsExcessivelyLongSearchTerms()
    {
        Assert.Throws<BusinessException>(() => ListRules.Text(new string('a', 121)));
    }

    [Fact]
    public void RejectsReversedDateOrAmountRanges()
    {
        Assert.Throws<BusinessException>(() => ListRules.Amounts(100, 50));
        var now = DateTimeOffset.UtcNow;
        Assert.Throws<BusinessException>(() => ListRules.Dates(now, now.AddDays(-1)));
    }
}
