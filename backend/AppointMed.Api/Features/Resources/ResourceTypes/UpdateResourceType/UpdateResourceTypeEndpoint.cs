using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Resources.ResourceTypes.UpdateResourceType;

public sealed class UpdateResourceTypeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/resource-types/{id:guid}", static async (
                Guid id,
                UpdateResourceTypeRequest request,
                IRequestHandler<UpdateResourceTypeRequest, Result<ResourceTypeResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ResourcesManage))
            .WithName("UpdateResourceType")
            .WithTags("ResourceTypes")
            .WithSummary("Update a resource type.")
            .Produces<ResourceTypeResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateResourceTypeRequest>>();
    }
}
