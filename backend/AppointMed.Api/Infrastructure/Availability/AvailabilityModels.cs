using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Infrastructure.Availability;

public static class AvailabilityLimits
{
    public const int MaxDateRangeDays = 62;
}

public sealed record AvailabilityQuery(
    Guid DoctorId,
    Guid ServiceId,
    DateOnly From,
    DateOnly To,
    Guid? ExcludeBookingId = null);

public sealed record AvailabilityResource(
    Guid Id,
    Guid ResourceTypeId,
    int Capacity);

public sealed record DoctorBookingOccupancy(
    Guid BookingId,
    int DoctorCapacityUnit,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    BookingStatus Status,
    DateTime? PendingExpiresAtUtc);

public sealed record ResourceOccupancy(
    Guid BookingId,
    Guid ResourceId,
    int CapacityUnit,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    BookingStatus Status,
    DateTime? PendingExpiresAtUtc);

public sealed record AvailabilityInput(
    Guid DoctorId,
    int DoctorCapacity,
    int ServiceDurationMinutes,
    IReadOnlySet<Guid> RequiredResourceTypeIds,
    DateOnly From,
    DateOnly To,
    DateTime NowUtc,
    BookingPolicy Policy,
    IReadOnlyList<WorkingHours> WorkingHours,
    IReadOnlyList<ScheduleException> ScheduleExceptions,
    IReadOnlySet<DateOnly> HolidayDates,
    IReadOnlyList<BlockedPeriod> BlockedPeriods,
    IReadOnlyList<DoctorBookingOccupancy> DoctorBookings,
    IReadOnlyList<ResourceOccupancy> ResourceReservations,
    IReadOnlyList<AvailabilityResource> Resources);

public sealed record AvailabilitySlot(
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    int DurationMinutes);

public sealed record AvailabilityDay(
    DateOnly Date,
    IReadOnlyList<AvailabilitySlot> Slots);

public sealed record AvailabilitySchedule(
    string TimeZoneId,
    int ServiceDurationMinutes,
    IReadOnlyList<AvailabilityDay> Days);

public sealed record AffectedBookingInfo(
    Guid Id,
    Guid DoctorId,
    Guid CustomerId,
    Guid ServiceId,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    BookingStatus Status);
