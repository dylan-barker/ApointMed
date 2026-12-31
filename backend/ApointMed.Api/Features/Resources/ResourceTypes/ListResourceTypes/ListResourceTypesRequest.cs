using ApointMed.Api.Common.Pagination;

namespace ApointMed.Api.Features.Resources.ResourceTypes.ListResourceTypes;

public sealed class ListResourceTypesRequest : PaginationParameters
{
    public string? Search { get; init; }

    public bool? IsActive { get; init; }
}
