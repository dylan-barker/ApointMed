using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Administration.Reports.GetReport;

public sealed class GetReportHandler
    : IRequestHandler<GetReportRequest, Result<ReportResponse>>
{
    private readonly AppDbContext _db;

    public GetReportHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ReportResponse>> HandleAsync(
        GetReportRequest request,
        CancellationToken cancellationToken)
    {
        var policy = await _db.BookingPolicies
            .AsNoTracking()
            .SingleAsync(candidate => candidate.Id == BookingPolicy.SingletonId, cancellationToken);
        var timeZone = AvailabilityCalculator.ResolveTimeZone(policy.ClinicTimeZoneId);
        var (rangeStartUtc, rangeEndUtc) =
            AvailabilityCalculator.GetLocalDateRangeUtc(request.From, request.To, timeZone);

        var bookings = await _db.Bookings
            .AsNoTracking()
            .Where(booking =>
                booking.StartDateTimeUtc >= rangeStartUtc &&
                booking.StartDateTimeUtc < rangeEndUtc)
            .Select(booking => new BookingRow(
                booking.DoctorId,
                booking.ServiceId,
                booking.Status,
                booking.StartDateTimeUtc,
                booking.EndDateTimeUtc))
            .ToListAsync(cancellationToken);

        var bookingDoctorIds = bookings.Select(booking => booking.DoctorId).Distinct().ToArray();
        var bookingServiceIds = bookings.Select(booking => booking.ServiceId).Distinct().ToArray();

        var doctors = await _db.Doctors
            .AsNoTracking()
            .Where(doctor => doctor.IsActive || bookingDoctorIds.Contains(doctor.Id))
            .Select(doctor => new DoctorRow(
                doctor.Id,
                doctor.User.FirstName,
                doctor.User.LastName,
                doctor.Capacity))
            .ToListAsync(cancellationToken);

        var services = bookingServiceIds.Length == 0
            ? []
            : await _db.Services
                .AsNoTracking()
                .Where(service => bookingServiceIds.Contains(service.Id))
                .Select(service => new ServiceRow(service.Id, service.Name))
                .ToListAsync(cancellationToken);

        var doctorIds = doctors.Select(doctor => doctor.Id).ToArray();
        var workingHours = doctorIds.Length == 0
            ? []
            : await _db.WorkingHours
                .AsNoTracking()
                .Where(hours => hours.IsActive && doctorIds.Contains(hours.DoctorId))
                .ToListAsync(cancellationToken);
        var scheduleExceptions = doctorIds.Length == 0
            ? []
            : await _db.ScheduleExceptions
                .AsNoTracking()
                .Where(exception =>
                    doctorIds.Contains(exception.DoctorId) &&
                    exception.Date >= request.From &&
                    exception.Date <= request.To)
                .ToListAsync(cancellationToken);
        var holidayDates = (await _db.Holidays
                .AsNoTracking()
                .Where(holiday =>
                    holiday.IsActive &&
                    holiday.Date >= request.From &&
                    holiday.Date <= request.To)
                .Select(holiday => holiday.Date)
                .ToListAsync(cancellationToken))
            .ToHashSet();
        var blockedPeriods = doctorIds.Length == 0
            ? []
            : await _db.BlockedPeriods
                .AsNoTracking()
                .Where(period =>
                    doctorIds.Contains(period.DoctorId) &&
                    period.IsActive &&
                    period.StartDateTimeUtc < rangeEndUtc &&
                    period.EndDateTimeUtc > rangeStartUtc)
                .ToListAsync(cancellationToken);

        var workingHoursByDoctor = workingHours.ToLookup(hours => hours.DoctorId);
        var scheduleExceptionsByDoctor = scheduleExceptions.ToLookup(exception => exception.DoctorId);
        var blockedPeriodsByDoctor = blockedPeriods.ToLookup(period => period.DoctorId);
        var bookedMinutesByDoctor = bookings
            .Where(booking => booking.Status != BookingStatus.Cancelled)
            .GroupBy(booking => booking.DoctorId)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(booking =>
                    (decimal)(booking.EndDateTimeUtc - booking.StartDateTimeUtc).TotalMinutes));
        var capacityMinutesByDoctor = doctors.ToDictionary(
            doctor => doctor.Id,
            doctor => CalculateCapacityMinutes(
                doctor,
                request.From,
                request.To,
                timeZone,
                workingHoursByDoctor[doctor.Id].ToArray(),
                scheduleExceptionsByDoctor[doctor.Id].ToArray(),
                holidayDates,
                blockedPeriodsByDoctor[doctor.Id].ToArray()));

        var statusCounts = Enum.GetValues<BookingStatus>()
            .ToDictionary(
                status => status,
                status => bookings.Count(booking => booking.Status == status));
        var totalBookings = bookings.Count;
        var bookingsByDoctor = doctors
            .OrderBy(doctor => doctor.LastName, StringComparer.Ordinal)
            .ThenBy(doctor => doctor.FirstName, StringComparer.Ordinal)
            .ThenBy(doctor => doctor.Id)
            .Select(doctor =>
            {
                var capacityMinutes = capacityMinutesByDoctor[doctor.Id];
                var bookedMinutes = bookedMinutesByDoctor.GetValueOrDefault(doctor.Id);
                return new ReportDoctorSummary(
                    doctor.Id,
                    $"{doctor.FirstName} {doctor.LastName}".Trim(),
                    bookings.Count(booking => booking.DoctorId == doctor.Id),
                    Rate(bookedMinutes, capacityMinutes));
            })
            .ToArray();
        var bookingsByService = services
            .OrderBy(service => service.Name, StringComparer.Ordinal)
            .ThenBy(service => service.Id)
            .Select(service => new ReportServiceSummary(
                service.Id,
                service.Name,
                bookings.Count(booking => booking.ServiceId == service.Id)))
            .ToArray();
        var totalCapacityMinutes = capacityMinutesByDoctor.Values.Sum();
        var totalBookedMinutes = bookedMinutesByDoctor.Values.Sum();

        return Result<ReportResponse>.Success(new ReportResponse(
            request.From,
            request.To,
            policy.ClinicTimeZoneId,
            totalBookings,
            Enum.GetValues<BookingStatus>()
                .Select(status => new ReportStatusCount(status, statusCounts[status]))
                .ToArray(),
            bookingsByDoctor,
            bookingsByService,
            Rate(statusCounts[BookingStatus.Cancelled], totalBookings),
            Rate(statusCounts[BookingStatus.NoShow], totalBookings),
            Rate(totalBookedMinutes, totalCapacityMinutes)));
    }

    private static decimal CalculateCapacityMinutes(
        DoctorRow doctor,
        DateOnly from,
        DateOnly to,
        TimeZoneInfo timeZone,
        IReadOnlyList<WorkingHours> workingHours,
        IReadOnlyList<ScheduleException> scheduleExceptions,
        IReadOnlySet<DateOnly> holidayDates,
        IReadOnlyList<BlockedPeriod> blockedPeriods)
    {
        var blockedIntervals = MergeIntervals(
            blockedPeriods.Select(period => (period.StartDateTimeUtc, period.EndDateTimeUtc)));
        var capacityMinutes = 0m;

        for (var date = from; date <= to; date = date.AddDays(1))
        {
            var windows = AvailabilityCalculator.GetLocalWindows(
                date,
                workingHours,
                scheduleExceptions,
                holidayDates);
            foreach (var window in windows)
            {
                var windowStartUtc = AvailabilityCalculator.ToUtcClamped(
                    date.ToDateTime(window.Start, DateTimeKind.Unspecified),
                    timeZone);
                var windowEndUtc = AvailabilityCalculator.ToUtcClamped(
                    date.ToDateTime(window.End, DateTimeKind.Unspecified),
                    timeZone);
                var minutes = (decimal)(windowEndUtc - windowStartUtc).TotalMinutes;
                if (minutes <= 0)
                {
                    continue;
                }

                var blockedMinutes = OverlapMinutes(blockedIntervals, windowStartUtc, windowEndUtc);
                capacityMinutes += Math.Max(0m, minutes - blockedMinutes) * doctor.Capacity;
            }
        }

        return capacityMinutes;
    }

    private static decimal OverlapMinutes(
        IReadOnlyList<(DateTime Start, DateTime End)> intervals,
        DateTime startUtc,
        DateTime endUtc)
    {
        var total = 0m;
        foreach (var (intervalStartUtc, intervalEndUtc) in intervals)
        {
            var overlapStartUtc = intervalStartUtc > startUtc ? intervalStartUtc : startUtc;
            var overlapEndUtc = intervalEndUtc < endUtc ? intervalEndUtc : endUtc;
            if (overlapEndUtc > overlapStartUtc)
            {
                total += (decimal)(overlapEndUtc - overlapStartUtc).TotalMinutes;
            }
        }

        return total;
    }

    private static (DateTime Start, DateTime End)[] MergeIntervals(
        IEnumerable<(DateTime Start, DateTime End)> intervals)
    {
        var merged = new List<(DateTime Start, DateTime End)>();
        foreach (var interval in intervals.OrderBy(candidate => candidate.Start))
        {
            if (merged.Count == 0 || interval.Start > merged[^1].End)
            {
                merged.Add(interval);
            }
            else if (interval.End > merged[^1].End)
            {
                merged[^1] = (merged[^1].Start, interval.End);
            }
        }

        return merged.ToArray();
    }

    private static decimal? Rate(decimal numerator, decimal denominator) =>
        denominator > 0
            ? decimal.Round(numerator / denominator, 4, MidpointRounding.AwayFromZero)
            : null;

    private sealed record BookingRow(
        Guid DoctorId,
        Guid ServiceId,
        BookingStatus Status,
        DateTime StartDateTimeUtc,
        DateTime EndDateTimeUtc);

    private sealed record DoctorRow(
        Guid Id,
        string FirstName,
        string LastName,
        int Capacity);

    private sealed record ServiceRow(Guid Id, string Name);
}
