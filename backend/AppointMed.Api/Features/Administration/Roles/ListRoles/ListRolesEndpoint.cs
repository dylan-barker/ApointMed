using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.Roles.ListRoles;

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
