using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Bookings.Shared;

namespace ApointMed.Api.Features.Bookings.ConfirmBooking;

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
