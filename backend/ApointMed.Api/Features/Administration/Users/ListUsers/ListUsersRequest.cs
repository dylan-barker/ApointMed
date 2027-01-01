using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Domain.Enums;

namespace ApointMed.Api.Features.Administration.Users.ListUsers;

public sealed class ListUsersRequest : PaginationParameters
{
    public string? Search { get; init; }

    public Role? Role { get; init; }

    public bool? IsActive { get; init; }
}
