using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Bookings.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Bookings;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Bookings.ConfirmBooking;

public sealed class ConfirmBookingHandler
    : IRequestHandler<ConfirmBookingRequest, Result<BookingResponse>>
{
    private readonly AppDbContext _db;
    private readonly BookingTransactionRunner _transactions;
    private readonly BookingLocks _locks;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ConfirmBookingHandler> _logger;

    public ConfirmBookingHandler(
        AppDbContext db,
        BookingTransactionRunner transactions,
        BookingLocks locks,
        ICurrentUser currentUser,
        AuditTrail auditTrail,
        TimeProvider timeProvider,
        ILogger<ConfirmBookingHandler> logger)
    {
        _db = db;
        _transactions = transactions;
        _locks = locks;
        _currentUser = currentUser;
        _auditTrail = auditTrail;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<BookingResponse>> HandleAsync(
        ConfirmBookingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _transactions.ExecuteAsync(
            token => ConfirmWithinTransactionAsync(request.Id, token),
            cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error.Type == ErrorType.Conflict)
            {
                _logger.LogWarning(
                    "Booking confirmation conflict. BookingId: {BookingId}, ErrorCode: {ErrorCode}",
                    request.Id,
                    result.Error.Code);
            }

            return Result<BookingResponse>.Failure(result.Error);
        }

        _logger.LogInformation("Booking {BookingId} confirmed.", result.Value.Id);
        return Result<BookingResponse>.Success(BookingResponseFactory.FromSnapshot(result.Value));
    }

    private async Task<Result<BookingSnapshot>> ConfirmWithinTransactionAsync(
        Guid bookingId,
        CancellationToken cancellationToken)
    {
        if (!await _locks.LockBookingAsync(bookingId, cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        var booking = await _db.Bookings
            .Include(candidate => candidate.Customer)
            .Include(candidate => candidate.Doctor)
            .SingleOrDefaultAsync(candidate => candidate.Id == bookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        var access = BookingAccess.EnsureManaged(_currentUser, booking);
        if (access.IsFailure)
        {
            return Result<BookingSnapshot>.Failure(access.Error);
        }

        if (!booking.CanTransitionTo(BookingStatus.Confirmed))
        {
            return Result<BookingSnapshot>.Failure(
                BookingErrors.InvalidTransition(booking.Status, BookingStatus.Confirmed));
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        if (booking.PendingExpiresAtUtc is not null && booking.PendingExpiresAtUtc <= nowUtc)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingExpired);
        }

        var previousStatus = booking.Status;
        booking.TransitionTo(BookingStatus.Confirmed);
        booking.PendingExpiresAtUtc = null;
        _auditTrail.Record(
            "booking_confirmed",
            nameof(Booking),
            booking.Id.ToString(),
            oldValues: new { status = previousStatus.ToString() },
            newValues: new { status = booking.Status.ToString() });
        await _db.SaveChangesAsync(cancellationToken);

        var resources = await _db.BookingResources
            .AsNoTracking()
            .Where(resource => resource.BookingId == booking.Id)
            .ToListAsync(cancellationToken);
        return Result<BookingSnapshot>.Success(BookingSnapshotFactory.Create(booking, resources));
    }
}
