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

namespace AppointMed.Api.Features.Bookings.CancelBooking;

public sealed class CancelBookingHandler
    : IRequestHandler<CancelBookingRequest, Result<BookingResponse>>
{
    private readonly AppDbContext _db;
    private readonly BookingTransactionRunner _transactions;
    private readonly BookingLocks _locks;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CancelBookingHandler> _logger;

    public CancelBookingHandler(
        AppDbContext db,
        BookingTransactionRunner transactions,
        BookingLocks locks,
        ICurrentUser currentUser,
        AuditTrail auditTrail,
        TimeProvider timeProvider,
        ILogger<CancelBookingHandler> logger)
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
        CancelBookingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _transactions.ExecuteAsync(
            token => CancelWithinTransactionAsync(request, token),
            cancellationToken);
        if (result.IsFailure)
        {
            if (result.Error.Type == ErrorType.Conflict)
            {
                _logger.LogWarning(
                    "Booking cancellation conflict. BookingId: {BookingId}, ErrorCode: {ErrorCode}",
                    request.Id,
                    result.Error.Code);
            }

            return Result<BookingResponse>.Failure(result.Error);
        }

        _logger.LogInformation("Booking {BookingId} cancelled.", result.Value.Id);
        return Result<BookingResponse>.Success(BookingResponseFactory.FromSnapshot(result.Value));
    }

    private async Task<Result<BookingSnapshot>> CancelWithinTransactionAsync(
        CancelBookingRequest request,
        CancellationToken cancellationToken)
    {
        if (!await _locks.LockBookingAsync(request.Id, cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        var booking = await _db.Bookings
            .Include(candidate => candidate.Customer)
            .Include(candidate => candidate.Doctor)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (booking is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        var access = BookingAccess.EnsureCancellation(_currentUser, booking, out var isStaff);
        if (access.IsFailure)
        {
            return Result<BookingSnapshot>.Failure(access.Error);
        }

        if (!booking.CanTransitionTo(BookingStatus.Cancelled))
        {
            return Result<BookingSnapshot>.Failure(
                BookingErrors.InvalidTransition(booking.Status, BookingStatus.Cancelled));
        }

        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        if (!isStaff)
        {
            var policy = await _db.BookingPolicies
                .AsNoTracking()
                .SingleAsync(candidate => candidate.Id == BookingPolicy.SingletonId, cancellationToken);
            var cutoffUtc = booking.StartDateTimeUtc
                .AddHours(-policy.PatientCancellationCutoffHours);
            if (nowUtc > cutoffUtc)
            {
                return Result<BookingSnapshot>.Failure(BookingErrors.CancellationCutoffPassed);
            }
        }

        var reason = isStaff
            ? request.Reason ?? CancellationReason.AdministratorRequest
            : CancellationReason.PatientRequest;
        var previousStatus = booking.Status;
        booking.TransitionTo(BookingStatus.Cancelled, reason, nowUtc);
        booking.PendingExpiresAtUtc = null;

        await _db.BookingResources
            .Where(resource => resource.BookingId == booking.Id)
            .ExecuteDeleteAsync(cancellationToken);
        _auditTrail.Record(
            "booking_cancelled",
            nameof(Booking),
            booking.Id.ToString(),
            oldValues: new { status = previousStatus.ToString() },
            newValues: new
            {
                status = booking.Status.ToString(),
                cancellationReason = booking.CancellationReason?.ToString(),
            });
        await _db.SaveChangesAsync(cancellationToken);

        return Result<BookingSnapshot>.Success(BookingSnapshotFactory.Create(booking, []));
    }
}
