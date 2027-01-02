using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Services.Shared;

namespace AppointMed.Api.Features.Services.SearchServices;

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
