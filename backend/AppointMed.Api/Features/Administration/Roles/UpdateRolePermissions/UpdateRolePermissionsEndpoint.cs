using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.Roles.UpdateRolePermissions;

public sealed class UpdateRolePermissionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/roles/{id:guid}/permissions", static async (
                Guid id,
                UpdateRolePermissionsRequest request,
                IRequestHandler<UpdateRolePermissionsRequest, Result<RoleResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.RolesManage))
            .WithName("UpdateRolePermissions")
            .WithTags("Administration")
            .WithSummary("Replace the permissions assigned to a role.")
            .Produces<RoleResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateRolePermissionsRequest>>();
    }
}
