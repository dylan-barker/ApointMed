using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.PermissionCatalog.ListPermissions;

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
