using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Resources.Resources.UpdateResource;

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
