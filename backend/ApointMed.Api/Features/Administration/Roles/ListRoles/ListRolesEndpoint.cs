using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Administration.Roles.ListRoles;

public sealed class ListRolesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/roles", static async (
                [AsParameters] ListRolesRequest request,
                IRequestHandler<ListRolesRequest, Result<IReadOnlyList<RoleResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.RolesManage))
            .WithName("ListRoles")
            .WithTags("Administration")
            .WithSummary("List roles with their assigned permissions.")
            .Produces<IReadOnlyList<RoleResponse>>();
    }
}
