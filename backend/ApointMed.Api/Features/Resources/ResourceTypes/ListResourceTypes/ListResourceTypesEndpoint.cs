using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Resources.Shared;

namespace ApointMed.Api.Features.Resources.ResourceTypes.ListResourceTypes;

public sealed class ListResourceTypesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/resource-types", static async (
                [AsParameters] ListResourceTypesRequest request,
                IRequestHandler<ListResourceTypesRequest, Result<PagedResult<ResourceTypeResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("ListResourceTypes")
            .WithTags("ResourceTypes")
            .WithSummary("List and page resource types.")
            .Produces<PagedResult<ResourceTypeResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListResourceTypesRequest>>();
    }
}
