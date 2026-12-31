using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Resources.Shared;

namespace ApointMed.Api.Features.Resources.Resources.SearchResources;

public sealed class SearchResourcesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/resources", static async (
                [AsParameters] SearchResourcesRequest request,
                IRequestHandler<SearchResourcesRequest, Result<PagedResult<ResourceSummaryResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("SearchResources")
            .WithTags("Resources")
            .WithSummary("Search and page bookable resources.")
            .Produces<PagedResult<ResourceSummaryResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<SearchResourcesRequest>>();
    }
}
