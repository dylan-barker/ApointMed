using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Availability;

public sealed class ScheduleConflictService : IScheduleConflictService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;

    public ScheduleConflictService(AppDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<AffectedBookingInfo>> FindForWorkingHoursAsync(
        Guid doctorId,
        WorkingHours replacement,
        CancellationToken cancellationToken)
    {
        var policy = await GetPolicyAsync(cancellationToken);
        var timeZone = AvailabilityCalculator.ResolveTimeZone(policy.ClinicTimeZoneId);

        var workingHours = await _db.WorkingHours
            .AsNoTracking()
            .Where(hours => hours.DoctorId == doctorId && hours.IsActive)
            .ToListAsync(cancellationToken);

        var candidateHours = workingHours
            .Where(hours => hours.Id != replacement.Id)
            .ToList();
        if (replacement.IsActive)
        {
            candidateHours.Add(replacement);
        }

        var exceptions = await _db.ScheduleExceptions
            .AsNoTracking()
            .Where(exception => exception.DoctorId == doctorId)
            .ToListAsync(cancellationToken);
        var holidays = await GetActiveHolidayDatesAsync(cancellationToken);
        var bookings = await GetActiveFutureBookingsAsync(doctorId, null, cancellationToken);

        return FilterBookingsOutsideSchedule(bookings, candidateHours, exceptions, holidays, timeZone);
    }

    public async Task<IReadOnlyList<AffectedBookingInfo>> FindForScheduleExceptionAsync(
        Guid doctorId,
        ScheduleException replacement,
        DateOnly? previousDate,
        CancellationToken cancellationToken)
    {
        var policy = await GetPolicyAsync(cancellationToken);
        var timeZone = AvailabilityCalculator.ResolveTimeZone(policy.ClinicTimeZoneId);

        var workingHours = await _db.WorkingHours
            .AsNoTracking()
            .Where(hours => hours.DoctorId == doctorId && hours.IsActive)
            .ToListAsync(cancellationToken);

        var exceptions = await _db.ScheduleExceptions
            .AsNoTracking()
            .Where(exception =>
                exception.DoctorId == doctorId &&
                (replacement.Id == Guid.Empty || exception.Id != replacement.Id))
            .ToListAsync(cancellationToken);
        exceptions.Add(replacement);

        var holidays = await GetActiveHolidayDatesAsync(cancellationToken);
        var firstDate = previousDate is null || replacement.Date <= previousDate.Value
            ? replacement.Date
            : previousDate.Value;
        var lastDate = previousDate is null || replacement.Date >= previousDate.Value
            ? replacement.Date
            : previousDate.Value;
        var (rangeStartUtc, rangeEndUtc) =
            AvailabilityCalculator.GetLocalDateRangeUtc(firstDate, lastDate, timeZone);
        var bookings = await GetActiveFutureBookingsAsync(
            doctorId,
            (rangeStartUtc, rangeEndUtc),
            cancellationToken);

        return FilterBookingsOutsideSchedule(bookings, workingHours, exceptions, holidays, timeZone);
    }

    public async Task<IReadOnlyList<AffectedBookingInfo>> FindForScheduleExceptionRemovalAsync(
        Guid doctorId,
        Guid exceptionId,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var policy = await GetPolicyAsync(cancellationToken);
        var timeZone = AvailabilityCalculator.ResolveTimeZone(policy.ClinicTimeZoneId);

        var workingHours = await _db.WorkingHours
            .AsNoTracking()
            .Where(hours => hours.DoctorId == doctorId && hours.IsActive)
            .ToListAsync(cancellationToken);

        var exceptions = await _db.ScheduleExceptions
            .AsNoTracking()
            .Where(exception => exception.DoctorId == doctorId && exception.Id != exceptionId)
            .ToListAsync(cancellationToken);

        var holidays = await GetActiveHolidayDatesAsync(cancellationToken);
        var (dayStartUtc, dayEndUtc) = AvailabilityCalculator.GetLocalDateRangeUtc(date, date, timeZone);
        var bookings = await GetActiveFutureBookingsAsync(doctorId, (dayStartUtc, dayEndUtc), cancellationToken);

        return FilterBookingsOutsideSchedule(bookings, workingHours, exceptions, holidays, timeZone);
    }

    public async Task<IReadOnlyList<AffectedBookingInfo>> FindForBlockedPeriodAsync(
        Guid doctorId,
        BlockedPeriod replacement,
        CancellationToken cancellationToken)
    {
        if (!replacement.IsActive)
        {
            return [];
        }

        var bookings = await GetActiveFutureBookingsAsync(doctorId, null, cancellationToken);
        return bookings
            .Where(booking =>
                booking.StartDateTimeUtc < replacement.EndDateTimeUtc &&
                booking.EndDateTimeUtc > replacement.StartDateTimeUtc)
            .ToArray();
    }

    public async Task<IReadOnlyList<AffectedBookingInfo>> FindForHolidayAsync(
        DateOnly date,
        bool active,
        CancellationToken cancellationToken)
    {
        if (!active)
        {
            return [];
        }

        var policy = await GetPolicyAsync(cancellationToken);
        var timeZone = AvailabilityCalculator.ResolveTimeZone(policy.ClinicTimeZoneId);
        var (dayStartUtc, dayEndUtc) = AvailabilityCalculator.GetLocalDateRangeUtc(date, date, timeZone);
        return await GetActiveFutureBookingsAsync(null, (dayStartUtc, dayEndUtc), cancellationToken);
    }

    private async Task<BookingPolicy> GetPolicyAsync(CancellationToken cancellationToken) =>
        await _db.BookingPolicies
            .AsNoTracking()
            .SingleAsync(policy => policy.Id == BookingPolicy.SingletonId, cancellationToken);

    private async Task<HashSet<DateOnly>> GetActiveHolidayDatesAsync(CancellationToken cancellationToken) =>
        (await _db.Holidays
            .AsNoTracking()
            .Where(holiday => holiday.IsActive)
            .Select(holiday => holiday.Date)
            .ToListAsync(cancellationToken))
        .ToHashSet();

    private async Task<List<AffectedBookingInfo>> GetActiveFutureBookingsAsync(
        Guid? doctorId,
        (DateTime StartUtc, DateTime EndUtc)? startRangeUtc,
        CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var query = _db.Bookings
            .AsNoTracking()
            .Where(booking =>
                booking.EndDateTimeUtc > nowUtc &&
                (booking.Status == BookingStatus.Confirmed ||
                 (booking.Status == BookingStatus.Pending &&
                  (booking.PendingExpiresAtUtc == null || booking.PendingExpiresAtUtc > nowUtc))));

        if (doctorId is not null)
        {
            query = query.Where(booking => booking.DoctorId == doctorId.Value);
        }

        if (startRangeUtc is not null)
        {
            query = query.Where(booking =>
                booking.StartDateTimeUtc >= startRangeUtc.Value.StartUtc &&
                booking.StartDateTimeUtc < startRangeUtc.Value.EndUtc);
        }

        return await query
            .OrderBy(booking => booking.StartDateTimeUtc)
            .ThenBy(booking => booking.Id)
            .Select(booking => new AffectedBookingInfo(
                booking.Id,
                booking.DoctorId,
                booking.CustomerId,
                booking.ServiceId,
                booking.StartDateTimeUtc,
                booking.EndDateTimeUtc,
                booking.Status))
            .ToListAsync(cancellationToken);
    }

    private static AffectedBookingInfo[] FilterBookingsOutsideSchedule(
        IReadOnlyList<AffectedBookingInfo> bookings,
        IReadOnlyList<WorkingHours> workingHours,
        IReadOnlyList<ScheduleException> exceptions,
        IReadOnlySet<DateOnly> holidays,
        TimeZoneInfo timeZone)
    {
        var affected = new List<AffectedBookingInfo>();
        foreach (var booking in bookings)
        {
            var localStart = AvailabilityCalculator.ToLocal(booking.StartDateTimeUtc, timeZone);
            var localDate = DateOnly.FromDateTime(localStart);
            var windows = AvailabilityCalculator.GetLocalWindows(localDate, workingHours, exceptions, holidays);
            if (!AvailabilityCalculator.IsBookingWithinWindows(
                    booking.StartDateTimeUtc,
                    booking.EndDateTimeUtc,
                    localDate,
                    windows,
                    timeZone))
            {
                affected.Add(booking);
            }
        }

        return affected.ToArray();
    }
}
