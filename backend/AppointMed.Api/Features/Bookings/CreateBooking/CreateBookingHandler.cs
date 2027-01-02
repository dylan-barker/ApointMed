using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Bookings.Shared;
using AppointMed.Api.Infrastructure.Bookings;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Bookings.CreateBooking;

public sealed class CreateBookingHandler
    : IRequestHandler<CreateBookingRequest, Result<BookingResponse>>
{
    private const int MaxIdempotencyKeyLength = 128;

    private readonly AppDbContext _db;
    private readonly IBookingReservationService _reservationService;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateBookingHandler> _logger;

    public CreateBookingHandler(
        AppDbContext db,
        IBookingReservationService reservationService,
        ICurrentUser currentUser,
        ILogger<CreateBookingHandler> logger)
    {
        _db = db;
        _reservationService = reservationService;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<BookingResponse>> HandleAsync(
        CreateBookingRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<BookingResponse>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."));
        }

        var idempotencyKey = request.IdempotencyKey?.Trim() ?? string.Empty;
        if (idempotencyKey.Length == 0 || idempotencyKey.Length > MaxIdempotencyKeyLength)
        {
            return Result<BookingResponse>.Failure(BookingErrors.InvalidIdempotencyKey);
        }

        var ownCustomerId = await _db.Customers
            .AsNoTracking()
            .Where(customer => customer.UserId == _currentUser.UserId.Value)
            .Select(customer => (Guid?)customer.Id)
            .SingleOrDefaultAsync(cancellationToken);
        var canCreateForOthers = _currentUser.HasPermission(Permissions.BookingsManage);
        Guid customerId;
        if (request.CustomerId is not null)
        {
            if (!canCreateForOthers && request.CustomerId != ownCustomerId)
            {
                return Result<BookingResponse>.Failure(Error.Forbidden(
                    OwnershipChecks.ForbiddenCode,
                    "You may only create bookings for your own customer profile."));
            }

            customerId = request.CustomerId.Value;
        }
        else if (ownCustomerId is not null)
        {
            customerId = ownCustomerId.Value;
        }
        else
        {
            return Result<BookingResponse>.Failure(BookingErrors.CustomerNotFound);
        }

        var result = await _reservationService.CreateAsync(
            new CreateBookingReservation(
                _currentUser.UserId.Value,
                idempotencyKey,
                customerId,
                request.DoctorId,
                request.ServiceId,
                request.StartDateTimeUtc.UtcDateTime,
                request.Notes),
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Type == ErrorType.Conflict)
            {
                _logger.LogWarning(
                    "Booking creation conflict. ErrorCode: {ErrorCode}, DoctorId: {DoctorId}, " +
                    "ServiceId: {ServiceId}, StartDateTimeUtc: {StartDateTimeUtc}",
                    result.Error.Code,
                    request.DoctorId,
                    request.ServiceId,
                    request.StartDateTimeUtc.UtcDateTime);
            }

            return Result<BookingResponse>.Failure(result.Error);
        }

        _logger.LogInformation(
            "Booking {BookingId} created for doctor {DoctorId}, service {ServiceId}, starting {StartDateTimeUtc}.",
            result.Value.Id,
            result.Value.DoctorId,
            result.Value.ServiceId,
            result.Value.StartDateTimeUtc);
        return Result<BookingResponse>.Success(BookingResponseFactory.FromSnapshot(result.Value));
    }
}
