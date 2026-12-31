using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;

namespace ApointMed.Api.Features.Availability.GetAvailableDates;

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
