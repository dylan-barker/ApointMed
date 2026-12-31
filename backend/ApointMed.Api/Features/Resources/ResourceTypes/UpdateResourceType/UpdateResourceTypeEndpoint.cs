using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Resources.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Resources.ResourceTypes.UpdateResourceType;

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
