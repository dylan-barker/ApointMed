using AppointMed.Api.Common.Pagination;

namespace AppointMed.Api.Features.Customers.SearchCustomers;

public sealed class SearchCustomersRequest : PaginationParameters
{
    public string? Search { get; init; }

    public bool? IsActive { get; init; }
}
