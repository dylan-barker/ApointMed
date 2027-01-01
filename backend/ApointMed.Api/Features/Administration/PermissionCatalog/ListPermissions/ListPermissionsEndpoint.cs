using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Administration.PermissionCatalog.ListPermissions;

public sealed class ListPermissionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/permissions", static async (
                [AsParameters] ListPermissionsRequest request,
                IRequestHandler<ListPermissionsRequest, Result<IReadOnlyList<PermissionResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.RolesManage))
            .WithName("ListPermissions")
            .WithTags("Administration")
            .WithSummary("List every permission that can be assigned to a role.")
            .Produces<IReadOnlyList<PermissionResponse>>();
    }
}
