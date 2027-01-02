using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.Users.ListUsers;

public sealed class ListUsersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/users", static async (
                [AsParameters] ListUsersRequest request,
                IRequestHandler<ListUsersRequest, Result<PagedResult<UserResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.UsersManage))
            .WithName("ListUsers")
            .WithTags("Administration")
            .WithSummary("Search and page user accounts with role and active-state filters.")
            .Produces<PagedResult<UserResponse>>()
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListUsersRequest>>();
    }
}
