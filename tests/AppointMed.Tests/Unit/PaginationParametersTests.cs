using AppointMed.Api.Common.Pagination;
using Xunit;

namespace AppointMed.Tests.Unit;

public class PaginationParametersTests
{
    [Fact]
    public void Defaults_AreFirstPageWithDefaultPageSize()
    {
        var parameters = new PaginationParameters();

        Assert.Equal(1, parameters.NormalizedPage);
        Assert.Equal(PaginationParameters.DefaultPageSize, parameters.NormalizedPageSize);
        Assert.Equal(0, parameters.Skip);
    }

    [Theory]
    [InlineData(0, PaginationParameters.DefaultPageSize)]
    [InlineData(-5, PaginationParameters.DefaultPageSize)]
    [InlineData(200, PaginationParameters.MaxPageSize)]
    [InlineData(50, 50)]
    public void NormalizedPageSize_ClampsToAllowedRange(int pageSize, int expected)
    {
        var parameters = new PaginationParameters { PageSize = pageSize };

        Assert.Equal(expected, parameters.NormalizedPageSize);
    }

    [Fact]
    public void Skip_IsCalculatedFromNormalizedValues()
    {
        var parameters = new PaginationParameters { Page = 4, PageSize = 25 };

        Assert.Equal(75, parameters.Skip);
    }

    [Fact]
    public void Empty_ReturnsNoItemsAndNormalizedPagination()
    {
        var result = PagedResult<string>.Empty(new PaginationParameters { PageSize = 500 });

        Assert.Empty(result.Items);
        Assert.Equal(1, result.Page);
        Assert.Equal(PaginationParameters.MaxPageSize, result.PageSize);
        Assert.Equal(0, result.TotalPages);
        Assert.False(result.HasNextPage);
        Assert.False(result.HasPreviousPage);
    }
}
