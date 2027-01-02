using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Resources.Shared;

namespace AppointMed.Api.Features.Resources.Resources.SearchResources;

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
