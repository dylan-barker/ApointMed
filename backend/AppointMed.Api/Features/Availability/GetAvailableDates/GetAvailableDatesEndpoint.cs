using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;

namespace AppointMed.Api.Features.Availability.GetAvailableDates;

public sealed class GetAvailableDatesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/availability/dates", static async (
                [AsParameters] GetAvailableDatesRequest request,
                IRequestHandler<GetAvailableDatesRequest, Result<AvailableDatesResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("GetAvailableDates")
            .WithTags("Availability")
            .WithSummary("List clinic-local dates with bookable slots within a limited date range.")
            .Produces<AvailableDatesResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<GetAvailableDatesRequest>>();
    }
}
