using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Infrastructure.Availability;

public sealed record LocalTimeWindow(TimeOnly Start, TimeOnly End);

/// <summary>
/// The single availability calculation engine. All conversions between clinic local time and UTC
/// happen here so the rest of the application only deals in one of the two zones at a time.
/// </summary>
public static class AvailabilityCalculator
{
    public static AvailabilitySchedule Calculate(AvailabilityInput input)
    {
        var timeZone = ResolveTimeZone(input.Policy.ClinicTimeZoneId);
        var days = new List<AvailabilityDay>();

        if (input.To < input.From ||
            input.ServiceDurationMinutes <= 0 ||
            input.Policy.SlotIntervalMinutes <= 0 ||
            input.DoctorCapacity <= 0)
        {
            return new AvailabilitySchedule(input.Policy.ClinicTimeZoneId, input.ServiceDurationMinutes, days);
        }

        var minimumStartUtc = input.NowUtc.AddMinutes(input.Policy.MinimumBookingNoticeMinutes);
        var maximumStartUtc = input.NowUtc.AddDays(input.Policy.BookingWindowDays);
        var blockedPeriods = input.BlockedPeriods.Where(period => period.IsActive).ToArray();
        var activeDoctorBookings = input.DoctorBookings
            .Where(booking => IsActiveBooking(booking.Status, booking.PendingExpiresAtUtc, input.NowUtc))
            .ToArray();
        var activeResourceReservations = input.ResourceReservations
            .Where(reservation => IsActiveBooking(
                reservation.Status,
                reservation.PendingExpiresAtUtc,
                input.NowUtc))
            .ToArray();
        var resourcesByType = input.Resources
            .Where(resource => resource.Capacity > 0)
            .GroupBy(resource => resource.ResourceTypeId)
            .ToDictionary(group => group.Key, group => group.ToArray());

        for (var date = input.From; date <= input.To; date = date.AddDays(1))
        {
            var slots = new List<AvailabilitySlot>();
            var windows = GetLocalWindows(
                date,
                input.WorkingHours,
                input.ScheduleExceptions,
                input.HolidayDates);

            foreach (var window in windows)
            {
                if (window.End <= window.Start)
                {
                    continue;
                }

                var localWindowStart = date.ToDateTime(window.Start, DateTimeKind.Unspecified);
                var localWindowEnd = date.ToDateTime(window.End, DateTimeKind.Unspecified);
                var windowEndUtc = ToUtcClamped(localWindowEnd, timeZone);

                for (var localStart = localWindowStart;
                     localStart.AddMinutes(input.ServiceDurationMinutes) <= localWindowEnd;
                     localStart = localStart.AddMinutes(input.Policy.SlotIntervalMinutes))
                {
                    var startUtc = TryToUtc(localStart, timeZone);
                    if (startUtc is null)
                    {
                        // The local start falls inside a daylight-saving gap.
                        continue;
                    }

                    var valueStartUtc = startUtc.Value;
                    var valueEndUtc = valueStartUtc.AddMinutes(input.ServiceDurationMinutes);
                    if (valueEndUtc > windowEndUtc)
                    {
                        continue;
                    }

                    if (valueStartUtc < minimumStartUtc || valueStartUtc > maximumStartUtc)
                    {
                        continue;
                    }

                    if (IsBlocked(blockedPeriods, valueStartUtc, valueEndUtc))
                    {
                        continue;
                    }

                    if (!HasDoctorCapacity(
                            input.DoctorCapacity,
                            activeDoctorBookings,
                            valueStartUtc,
                            valueEndUtc))
                    {
                        continue;
                    }

                    if (!HasRequiredResources(
                            input.RequiredResourceTypeIds,
                            resourcesByType,
                            activeResourceReservations,
                            valueStartUtc,
                            valueEndUtc))
                    {
                        continue;
                    }

                    var localEnd = ToLocal(valueEndUtc, timeZone);
                    slots.Add(new AvailabilitySlot(
                        valueStartUtc,
                        valueEndUtc,
                        DateOnly.FromDateTime(localStart),
                        TimeOnly.FromDateTime(localStart),
                        TimeOnly.FromDateTime(localEnd),
                        input.ServiceDurationMinutes));
                }
            }

            days.Add(new AvailabilityDay(date, slots));
        }

        return new AvailabilitySchedule(input.Policy.ClinicTimeZoneId, input.ServiceDurationMinutes, days);
    }

    public static IReadOnlyList<LocalTimeWindow> GetLocalWindows(
        DateOnly date,
        IReadOnlyList<WorkingHours> workingHours,
        IReadOnlyList<ScheduleException> scheduleExceptions,
        IReadOnlySet<DateOnly> holidayDates)
    {
        if (holidayDates.Contains(date))
        {
            return [];
        }

        var exception = scheduleExceptions.FirstOrDefault(candidate => candidate.Date == date);
        if (exception is not null)
        {
            if (!exception.IsAvailable ||
                exception.StartTime is null ||
                exception.EndTime is null ||
                exception.EndTime <= exception.StartTime)
            {
                return [];
            }

            return [new LocalTimeWindow(exception.StartTime.Value, exception.EndTime.Value)];
        }

        return workingHours
            .Where(hours => hours.IsActive && hours.DayOfWeek == date.DayOfWeek)
            .Select(hours => new LocalTimeWindow(hours.StartTime, hours.EndTime))
            .Where(window => window.End > window.Start)
            .OrderBy(window => window.Start)
            .ToArray();
    }

    public static bool IsBookingWithinWindows(
        DateTime startUtc,
        DateTime endUtc,
        DateOnly localDate,
        IReadOnlyList<LocalTimeWindow> windows,
        TimeZoneInfo timeZone)
    {
        foreach (var window in windows)
        {
            var windowStartLocal = localDate.ToDateTime(window.Start, DateTimeKind.Unspecified);
            var windowEndLocal = localDate.ToDateTime(window.End, DateTimeKind.Unspecified);
            var windowStartUtc = TryToUtc(windowStartLocal, timeZone);
            if (windowStartUtc is null)
            {
                continue;
            }

            var windowEndUtc = ToUtcClamped(windowEndLocal, timeZone);
            if (startUtc >= windowStartUtc.Value && endUtc <= windowEndUtc)
            {
                return true;
            }
        }

        return false;
    }

    public static TimeZoneInfo ResolveTimeZone(string clinicTimeZoneId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(clinicTimeZoneId);
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            throw new InvalidOperationException(
                $"Clinic time zone '{clinicTimeZoneId}' is not a valid IANA time zone.",
                exception);
        }
    }

    /// <summary>
    /// Converts clinic local wall-clock time to UTC. Returns null for local times that do not exist
    /// because of a daylight-saving forward transition.
    /// </summary>
    public static DateTime? TryToUtc(DateTime localDateTime, TimeZoneInfo timeZone)
    {
        var local = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        if (timeZone.IsInvalidTime(local))
        {
            return null;
        }

        if (timeZone.IsAmbiguousTime(local))
        {
            var offsets = timeZone.GetAmbiguousTimeOffsets(local);
            var standardOffset = offsets
                .OrderBy(offset => Math.Abs((offset - timeZone.BaseUtcOffset).Ticks))
                .First();
            return DateTime.SpecifyKind(local - standardOffset, DateTimeKind.Utc);
        }

        return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(local, timeZone), DateTimeKind.Utc);
    }

    /// <summary>
    /// Converts a local boundary to UTC, shifting a boundary inside a daylight-saving gap forward
    /// by the size of the gap.
    /// </summary>
    public static DateTime ToUtcClamped(DateTime localDateTime, TimeZoneInfo timeZone)
    {
        var local = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        if (!timeZone.IsInvalidTime(local))
        {
            return TryToUtc(local, timeZone)!.Value;
        }

        var gapEnd = local;
        while (timeZone.IsInvalidTime(gapEnd))
        {
            gapEnd = gapEnd.AddMinutes(1);
        }

        var gapStart = local;
        while (timeZone.IsInvalidTime(gapStart.AddMinutes(-1)))
        {
            gapStart = gapStart.AddMinutes(-1);
        }

        var shifted = local + (gapEnd - gapStart);
        return TryToUtc(shifted, timeZone)!.Value;
    }

    public static DateTime ToLocal(DateTime utcDateTime, TimeZoneInfo timeZone) =>
        DateTime.SpecifyKind(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc), timeZone),
            DateTimeKind.Unspecified);

    public static (DateTime StartUtc, DateTime EndUtc) GetLocalDateRangeUtc(
        DateOnly from,
        DateOnly to,
        TimeZoneInfo timeZone)
    {
        var startLocal = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var endLocal = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return (ToUtcClamped(startLocal, timeZone), ToUtcClamped(endLocal, timeZone));
    }

    private static bool IsActiveBooking(BookingStatus status, DateTime? pendingExpiresAtUtc, DateTime nowUtc) =>
        status == BookingStatus.Confirmed ||
        (status == BookingStatus.Pending && (pendingExpiresAtUtc is null || pendingExpiresAtUtc > nowUtc));

    private static bool IsBlocked(
        IReadOnlyList<BlockedPeriod> blockedPeriods,
        DateTime startUtc,
        DateTime endUtc) =>
        blockedPeriods.Any(period => period.StartDateTimeUtc < endUtc && period.EndDateTimeUtc > startUtc);

    private static bool HasDoctorCapacity(
        int doctorCapacity,
        IReadOnlyList<DoctorBookingOccupancy> bookings,
        DateTime startUtc,
        DateTime endUtc)
    {
        var occupiedUnits = new HashSet<int>();
        foreach (var booking in bookings)
        {
            if (booking.StartDateTimeUtc < endUtc && booking.EndDateTimeUtc > startUtc)
            {
                occupiedUnits.Add(booking.DoctorCapacityUnit);
            }
        }

        for (var unit = 1; unit <= doctorCapacity; unit++)
        {
            if (!occupiedUnits.Contains(unit))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasRequiredResources(
        IReadOnlySet<Guid> requiredResourceTypeIds,
        IReadOnlyDictionary<Guid, AvailabilityResource[]> resourcesByType,
        IReadOnlyList<ResourceOccupancy> reservations,
        DateTime startUtc,
        DateTime endUtc)
    {
        foreach (var resourceTypeId in requiredResourceTypeIds)
        {
            if (!resourcesByType.TryGetValue(resourceTypeId, out var resources) || resources.Length == 0)
            {
                return false;
            }

            var hasFreeUnit = false;
            foreach (var resource in resources)
            {
                var occupiedUnits = new HashSet<int>();
                foreach (var reservation in reservations)
                {
                    if (reservation.ResourceId == resource.Id &&
                        reservation.StartDateTimeUtc < endUtc &&
                        reservation.EndDateTimeUtc > startUtc)
                    {
                        occupiedUnits.Add(reservation.CapacityUnit);
                    }
                }

                for (var unit = 1; unit <= resource.Capacity; unit++)
                {
                    if (!occupiedUnits.Contains(unit))
                    {
                        hasFreeUnit = true;
                        break;
                    }
                }

                if (hasFreeUnit)
                {
                    break;
                }
            }

            if (!hasFreeUnit)
            {
                return false;
            }
        }

        return true;
    }
}
