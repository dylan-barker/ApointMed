using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Bookings.Shared;

namespace AppointMed.Api.Features.Bookings.ConfirmBooking;

public sealed class ConfirmBookingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/bookings/{id:guid}/confirm", static async (
                Guid id,
                IRequestHandler<ConfirmBookingRequest, Result<BookingResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new ConfirmBookingRequest { Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("ConfirmBooking")
            .WithTags("Bookings")
            .WithSummary("Confirm a pending booking as the assigned doctor or an administrator.")
            .Produces<BookingResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
