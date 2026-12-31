using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Resources.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Resources.ResourceTypes.CreateResourceType;

public sealed class CreateResourceTypeEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/resource-types", static async (
                CreateResourceTypeRequest request,
                IRequestHandler<CreateResourceTypeRequest, Result<ResourceTypeResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/resource-types/{result.Value.Id}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ResourcesManage))
            .WithName("CreateResourceType")
            .WithTags("ResourceTypes")
            .WithSummary("Create a resource type such as a consultation room.")
            .Produces<ResourceTypeResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateResourceTypeRequest>>();
    }
}
