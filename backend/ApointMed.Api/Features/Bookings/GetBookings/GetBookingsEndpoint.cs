using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Bookings.Shared;

namespace ApointMed.Api.Features.Bookings.GetBookings;

public sealed class GetBookingsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        MapGet(
            app,
            "/api/bookings",
            "GetBookings",
            "List and filter bookings within the caller's access scope.",
            scope: null);
        MapGet(
            app,
            "/api/bookings/upcoming",
            "GetUpcomingBookings",
            "List upcoming pending and confirmed bookings.",
            scope: BookingListScope.Upcoming);
        MapGet(
            app,
            "/api/bookings/past",
            "GetPastBookings",
            "List past bookings.",
            scope: BookingListScope.Past);
        MapGet(
            app,
            "/api/bookings/history",
            "GetBookingHistory",
            "List booking history.",
            scope: BookingListScope.History);
    }

    private static void MapGet(
        IEndpointRouteBuilder app,
        string pattern,
        string name,
        string summary,
        BookingListScope? scope)
    {
        app.MapGet(pattern, async (
                [AsParameters] GetBookingsRequest request,
                IRequestHandler<GetBookingsRequest, Result<PagedResult<BookingResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                if (scope is not null)
                {
                    request.Scope = scope.Value;
                }

                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName(name)
            .WithTags("Bookings")
            .WithSummary(summary)
            .Produces<PagedResult<BookingResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<GetBookingsRequest>>();
    }
}
