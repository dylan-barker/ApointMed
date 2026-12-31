using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;

namespace ApointMed.Api.Features.Availability.GetAvailableSlots;

public sealed class GetAvailableSlotsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/availability/slots", static async (
                [AsParameters] GetAvailableSlotsRequest request,
                IRequestHandler<GetAvailableSlotsRequest, Result<AvailableSlotsResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("GetAvailableSlots")
            .WithTags("Availability")
            .WithSummary("List bookable time slots for a doctor, service and clinic-local date.")
            .Produces<AvailableSlotsResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<GetAvailableSlotsRequest>>();
    }
}
