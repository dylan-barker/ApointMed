using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Bookings.Shared;

namespace ApointMed.Api.Features.Bookings.UpdateBooking;

public sealed class UpdateBookingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/bookings/{id:guid}", static async (
                Guid id,
                UpdateBookingRequest request,
                IRequestHandler<UpdateBookingRequest, Result<BookingResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("UpdateBooking")
            .WithTags("Bookings")
            .WithSummary("Reschedule a pending or confirmed booking.")
            .Produces<BookingResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateBookingRequest>>();
    }
}
