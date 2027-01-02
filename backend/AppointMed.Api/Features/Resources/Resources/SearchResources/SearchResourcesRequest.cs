using AppointMed.Api.Common.Pagination;

namespace AppointMed.Api.Features.Resources.Resources.SearchResources;

public sealed class SearchResourcesRequest : PaginationParameters
{
    public string? Search { get; init; }

    public Guid? ResourceTypeId { get; init; }

    public bool? IsActive { get; init; }
}
