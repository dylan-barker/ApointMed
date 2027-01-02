using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Bookings.Shared;

namespace AppointMed.Api.Features.Bookings.CompleteBooking;

public sealed class CompleteBookingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/bookings/{id:guid}/complete", static async (
                Guid id,
                IRequestHandler<CompleteBookingRequest, Result<BookingResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new CompleteBookingRequest { Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("CompleteBooking")
            .WithTags("Bookings")
            .WithSummary("Complete a started confirmed booking as the assigned doctor or an administrator.")
            .Produces<BookingResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
