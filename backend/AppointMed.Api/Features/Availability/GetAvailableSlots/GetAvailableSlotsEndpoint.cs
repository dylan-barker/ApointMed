using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;

namespace AppointMed.Api.Features.Availability.GetAvailableSlots;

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
