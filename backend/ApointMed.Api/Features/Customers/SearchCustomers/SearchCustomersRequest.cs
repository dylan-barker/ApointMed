using ApointMed.Api.Common.Pagination;

namespace ApointMed.Api.Features.Customers.SearchCustomers;

public sealed class SearchCustomersRequest : PaginationParameters
{
    public string? Search { get; init; }

    public bool? IsActive { get; init; }
}
