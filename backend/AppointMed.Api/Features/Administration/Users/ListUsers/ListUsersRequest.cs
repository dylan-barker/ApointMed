using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Features.Administration.Users.ListUsers;

public sealed class ListUsersRequest : PaginationParameters
{
    public string? Search { get; init; }

    public Role? Role { get; init; }

    public bool? IsActive { get; init; }
}
