using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Bookings;

public sealed class BookingExpiryService : IBookingExpiryService
{
    private const int BatchSize = 200;

    private readonly AppDbContext _db;
    private readonly BookingTransactionRunner _transactions;
    private readonly BookingLocks _locks;
    private readonly AuditTrail _auditTrail;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BookingExpiryService> _logger;

    public BookingExpiryService(
        AppDbContext db,
        BookingTransactionRunner transactions,
        BookingLocks locks,
        AuditTrail auditTrail,
        TimeProvider timeProvider,
        ILogger<BookingExpiryService> logger)
    {
        _db = db;
        _transactions = transactions;
        _locks = locks;
        _auditTrail = auditTrail;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<int> ExpirePendingAsync(CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var bookingIds = await _db.Bookings
            .AsNoTracking()
            .Where(booking =>
                booking.Status == BookingStatus.Pending &&
                booking.PendingExpiresAtUtc != null &&
                booking.PendingExpiresAtUtc <= nowUtc)
            .OrderBy(booking => booking.PendingExpiresAtUtc)
            .Take(BatchSize)
            .Select(booking => booking.Id)
            .ToListAsync(cancellationToken);

        var expiredCount = 0;
        foreach (var bookingId in bookingIds)
        {
            var result = await _transactions.ExecuteAsync(
                token => ExpireWithinTransactionAsync(bookingId, nowUtc, token),
                cancellationToken);
            if (result.IsSuccess && result.Value)
            {
                expiredCount++;
            }
            else if (result.IsFailure)
            {
                _logger.LogWarning(
                    "Pending booking expiry failed. BookingId: {BookingId}, ErrorCode: {ErrorCode}",
                    bookingId,
                    result.Error.Code);
            }

            _db.ChangeTracker.Clear();
        }

        if (expiredCount > 0)
        {
            _logger.LogInformation("Expired {ExpiredCount} pending bookings.", expiredCount);
        }

        return expiredCount;
    }

    private async Task<Result<bool>> ExpireWithinTransactionAsync(
        Guid bookingId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (!await _locks.LockBookingAsync(bookingId, cancellationToken))
        {
            return Result<bool>.Success(false);
        }

        var booking = await _db.Bookings.SingleOrDefaultAsync(
            candidate => candidate.Id == bookingId,
            cancellationToken);
        if (booking is null ||
            booking.Status != BookingStatus.Pending ||
            booking.PendingExpiresAtUtc is null ||
            booking.PendingExpiresAtUtc > nowUtc)
        {
            return Result<bool>.Success(false);
        }

        await _db.BookingResources
            .Where(resource => resource.BookingId == booking.Id)
            .ExecuteDeleteAsync(cancellationToken);
        booking.TransitionTo(BookingStatus.Cancelled, CancellationReason.Expired, nowUtc);
        booking.PendingExpiresAtUtc = null;
        _auditTrail.Record(
            "booking_expired",
            nameof(Booking),
            booking.Id.ToString(),
            newValues: new
            {
                status = booking.Status.ToString(),
                cancellationReason = booking.CancellationReason?.ToString(),
            });
        await _db.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
