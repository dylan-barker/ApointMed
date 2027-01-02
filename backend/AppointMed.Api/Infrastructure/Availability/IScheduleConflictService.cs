using AppointMed.Api.Domain.Entities;

namespace AppointMed.Api.Infrastructure.Availability;

public interface IScheduleConflictService
{
    Task<IReadOnlyList<AffectedBookingInfo>> FindForWorkingHoursAsync(
        Guid doctorId,
        WorkingHours replacement,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AffectedBookingInfo>> FindForScheduleExceptionAsync(
        Guid doctorId,
        ScheduleException replacement,
        DateOnly? previousDate,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AffectedBookingInfo>> FindForScheduleExceptionRemovalAsync(
        Guid doctorId,
        Guid exceptionId,
        DateOnly date,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AffectedBookingInfo>> FindForBlockedPeriodAsync(
        Guid doctorId,
        BlockedPeriod replacement,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<AffectedBookingInfo>> FindForHolidayAsync(
        DateOnly date,
        bool active,
        CancellationToken cancellationToken);
}
