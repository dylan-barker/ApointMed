using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Resources.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Resources.Resources.UpdateResource;

public sealed class UpdateResourceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/resources/{id:guid}", static async (
                Guid id,
                UpdateResourceRequest request,
                IRequestHandler<UpdateResourceRequest, Result<ResourceResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ResourcesManage))
            .WithName("UpdateResource")
            .WithTags("Resources")
            .WithSummary("Update a bookable resource and its capacity.")
            .Produces<ResourceResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateResourceRequest>>();
    }
}
