using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Bookings.Shared;

namespace AppointMed.Api.Features.Bookings.CancelBooking;

public sealed class CancelBookingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/bookings/{id:guid}/cancel", static async (
                Guid id,
                CancelBookingRequest? request,
                IRequestHandler<CancelBookingRequest, Result<BookingResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    (request ?? new CancelBookingRequest()) with { Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("CancelBooking")
            .WithTags("Bookings")
            .WithSummary("Cancel a pending or confirmed booking and release its resources.")
            .Produces<BookingResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CancelBookingRequest>>();
    }
}
