using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Resources.Resources.CreateResource;

public sealed class CreateResourceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/resources", static async (
                CreateResourceRequest request,
                IRequestHandler<CreateResourceRequest, Result<ResourceResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/resources/{result.Value.Id}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ResourcesManage))
            .WithName("CreateResource")
            .WithTags("Resources")
            .WithSummary("Create a bookable resource with a capacity.")
            .Produces<ResourceResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateResourceRequest>>();
    }
}
