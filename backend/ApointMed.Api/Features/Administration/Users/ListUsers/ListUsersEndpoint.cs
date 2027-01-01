using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Administration.Users.ListUsers;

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
