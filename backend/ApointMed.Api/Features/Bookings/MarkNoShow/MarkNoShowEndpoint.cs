using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Bookings.Shared;

namespace ApointMed.Api.Features.Bookings.MarkNoShow;

public sealed class MarkNoShowEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/bookings/{id:guid}/no-show", static async (
                Guid id,
                IRequestHandler<MarkNoShowRequest, Result<BookingResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new MarkNoShowRequest { Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("MarkBookingNoShow")
            .WithTags("Bookings")
            .WithSummary("Mark a started confirmed booking as no-show.")
            .Produces<BookingResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
