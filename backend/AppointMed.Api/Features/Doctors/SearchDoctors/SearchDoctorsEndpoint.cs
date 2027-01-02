using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Doctors.Shared;

namespace AppointMed.Api.Features.Doctors.SearchDoctors;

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
