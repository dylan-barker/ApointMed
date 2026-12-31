using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Doctors.Shared;

namespace ApointMed.Api.Features.Doctors.SearchDoctors;

public sealed class SearchDoctorsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/doctors", static async (
                [AsParameters] SearchDoctorsRequest request,
                IRequestHandler<SearchDoctorsRequest, Result<PagedResult<DoctorSummaryResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("SearchDoctors")
            .WithTags("Doctors")
            .WithSummary("Search and page doctors with optional specialty and service filters.")
            .Produces<PagedResult<DoctorSummaryResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<SearchDoctorsRequest>>();
    }
}
