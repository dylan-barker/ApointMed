using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Bookings.Shared;
using AppointMed.Api.Infrastructure.Bookings;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Bookings.UpdateBooking;

public sealed class UpdateBookingHandler
    : IRequestHandler<UpdateBookingRequest, Result<BookingResponse>>
{
    private readonly AppDbContext _db;
    private readonly IBookingReservationService _reservationService;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<UpdateBookingHandler> _logger;

    public UpdateBookingHandler(
        AppDbContext db,
        IBookingReservationService reservationService,
        ICurrentUser currentUser,
        ILogger<UpdateBookingHandler> logger)
    {
        _db = db;
        _reservationService = reservationService;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<BookingResponse>> HandleAsync(
        UpdateBookingRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await _db.Bookings
            .AsNoTracking()
            .Include(candidate => candidate.Customer)
            .Include(candidate => candidate.Doctor)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (booking is null)
        {
            return Result<BookingResponse>.Failure(BookingErrors.BookingNotFound);
        }

        var access = BookingAccess.EnsureReschedule(_currentUser, booking);
        if (access.IsFailure)
        {
            return Result<BookingResponse>.Failure(access.Error);
        }

        var result = await _reservationService.RescheduleAsync(
            new RescheduleBookingReservation(
                booking.Id,
                request.DoctorId ?? booking.DoctorId,
                request.ServiceId ?? booking.ServiceId,
                request.StartDateTimeUtc?.UtcDateTime ?? booking.StartDateTimeUtc,
                request.Notes ?? booking.Notes),
            cancellationToken);

        if (result.IsFailure)
        {
            if (result.Error.Type == ErrorType.Conflict)
            {
                _logger.LogWarning(
                    "Booking {BookingId} reschedule conflict. ErrorCode: {ErrorCode}",
                    booking.Id,
                    result.Error.Code);
            }

            return Result<BookingResponse>.Failure(result.Error);
        }

        _logger.LogInformation(
            "Booking {BookingId} rescheduled to doctor {DoctorId}, service {ServiceId}, {StartDateTimeUtc}.",
            result.Value.Id,
            result.Value.DoctorId,
            result.Value.ServiceId,
            result.Value.StartDateTimeUtc);
        return Result<BookingResponse>.Success(BookingResponseFactory.FromSnapshot(result.Value));
    }
}
