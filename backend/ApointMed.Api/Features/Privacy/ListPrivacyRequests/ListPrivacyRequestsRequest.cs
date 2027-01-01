using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Domain.Enums;

namespace ApointMed.Api.Features.Privacy.ListPrivacyRequests;

public sealed class ListPrivacyRequestsRequest : PaginationParameters
{
    public PrivacyRequestType? Type { get; init; }

    public PrivacyRequestStatus? Status { get; init; }

    public string? Search { get; init; }
}
