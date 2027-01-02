using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Bookings.Shared;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AppointMed.Api.Features.Bookings.CreateBooking;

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
