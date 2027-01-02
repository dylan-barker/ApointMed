using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Features.Privacy.ListPrivacyRequests;

public sealed class ListPrivacyRequestsRequest : PaginationParameters
{
    public PrivacyRequestType? Type { get; init; }

    public PrivacyRequestStatus? Status { get; init; }

    public string? Search { get; init; }
}
