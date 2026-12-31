using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Services.Shared;

namespace ApointMed.Api.Features.Services.SearchServices;

public sealed class SearchServicesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/services", static async (
                [AsParameters] SearchServicesRequest request,
                IRequestHandler<SearchServicesRequest, Result<PagedResult<ServiceSummaryResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("SearchServices")
            .WithTags("Services")
            .WithSummary("Search and page services with doctor and resource type filters.")
            .Produces<PagedResult<ServiceSummaryResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<SearchServicesRequest>>();
    }
}
