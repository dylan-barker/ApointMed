using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Bookings.Shared;
using ApointMed.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ApointMed.Api.Features.Bookings.CreateBooking;

public sealed class CreateBookingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/bookings", static async (
                [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
                CreateBookingRequest request,
                IRequestHandler<CreateBookingRequest, Result<BookingResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    request with { IdempotencyKey = idempotencyKey ?? string.Empty },
                    cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/bookings/{result.Value.Id}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.BookingsCreate))
            .WithName("CreateBooking")
            .WithTags("Bookings")
            .WithSummary("Create a pending booking with concurrency-safe slot allocation.")
            .Produces<BookingResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateBookingRequest>>();
    }
}
