using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Availability;
using WorkingHoursEntity = AppointMed.Api.Domain.Entities.WorkingHours;

namespace AppointMed.Api.Features.Availability.Shared;

public sealed record AvailableSlotResponse(
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    DateOnly LocalDate,
    TimeOnly LocalStartTime,
    TimeOnly LocalEndTime,
    int DurationMinutes);

public sealed record AvailableSlotsResponse(
    Guid DoctorId,
    Guid ServiceId,
    DateOnly Date,
    string TimeZoneId,
    int DurationMinutes,
    IReadOnlyList<AvailableSlotResponse> Slots);

public sealed record AvailableDateResponse(DateOnly Date, int AvailableSlotCount);

public sealed record AvailableDatesResponse(
    Guid DoctorId,
    Guid ServiceId,
    DateOnly From,
    DateOnly To,
    string TimeZoneId,
    IReadOnlyList<AvailableDateResponse> Dates);

public sealed record WorkingHoursResponse(
    Guid Id,
    Guid DoctorId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record HolidayResponse(
    Guid Id,
    DateOnly Date,
    string Name,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ScheduleExceptionResponse(
    Guid Id,
    Guid DoctorId,
    DateOnly Date,
    bool IsAvailable,
    TimeOnly? StartTime,
    TimeOnly? EndTime,
    string? Reason,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record BlockedPeriodResponse(
    Guid Id,
    Guid DoctorId,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    string Reason,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record AffectedBookingResponse(
    Guid Id,
    Guid DoctorId,
    Guid CustomerId,
    Guid ServiceId,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    BookingStatus Status);

public static class AvailabilityResponseFactory
{
    public static AvailableSlotResponse ToSlot(AvailabilitySlot slot) =>
        new(
            slot.StartDateTimeUtc,
            slot.EndDateTimeUtc,
            slot.LocalDate,
            slot.LocalStartTime,
            slot.LocalEndTime,
            slot.DurationMinutes);

    public static WorkingHoursResponse ToResponse(WorkingHoursEntity workingHours) =>
        new(
            workingHours.Id,
            workingHours.DoctorId,
            workingHours.DayOfWeek,
            workingHours.StartTime,
            workingHours.EndTime,
            workingHours.IsActive,
            workingHours.CreatedAtUtc,
            workingHours.UpdatedAtUtc);

    public static HolidayResponse ToResponse(Holiday holiday) =>
        new(
            holiday.Id,
            holiday.Date,
            holiday.Name,
            holiday.IsActive,
            holiday.CreatedAtUtc,
            holiday.UpdatedAtUtc);

    public static ScheduleExceptionResponse ToResponse(ScheduleException exception) =>
        new(
            exception.Id,
            exception.DoctorId,
            exception.Date,
            exception.IsAvailable,
            exception.StartTime,
            exception.EndTime,
            exception.Reason,
            exception.CreatedAtUtc,
            exception.UpdatedAtUtc);

    public static BlockedPeriodResponse ToResponse(BlockedPeriod period) =>
        new(
            period.Id,
            period.DoctorId,
            period.StartDateTimeUtc,
            period.EndDateTimeUtc,
            period.Reason,
            period.IsActive,
            period.CreatedAtUtc,
            period.UpdatedAtUtc);

    public static AffectedBookingResponse ToAffected(AffectedBookingInfo booking) =>
        new(
            booking.Id,
            booking.DoctorId,
            booking.CustomerId,
            booking.ServiceId,
            booking.StartDateTimeUtc,
            booking.EndDateTimeUtc,
            booking.Status);
}

public static class ScheduleConflictErrors
{
    public const string Code = "schedule_change_affects_bookings";

    public static Error From(IReadOnlyList<AffectedBookingInfo> affectedBookings)
    {
        var response = affectedBookings.Select(AvailabilityResponseFactory.ToAffected).ToArray();
        return new Error(
            Code,
            "This schedule change would leave existing appointments outside the doctor's schedule. " +
            "Reschedule or cancel the affected appointments first.",
            ErrorType.Conflict)
        {
            Extensions = new Dictionary<string, object?>
            {
                ["affectedBookings"] = response,
            },
        };
    }
}
