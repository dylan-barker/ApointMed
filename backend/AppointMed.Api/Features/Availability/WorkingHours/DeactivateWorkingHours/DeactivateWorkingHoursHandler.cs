using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using WorkingHoursEntity = AppointMed.Api.Domain.Entities.WorkingHours;

namespace AppointMed.Api.Features.Availability.WorkingHours.DeactivateWorkingHours;

public sealed class DeactivateWorkingHoursHandler
    : IRequestHandler<DeactivateWorkingHoursRequest, Result>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public DeactivateWorkingHoursHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result> HandleAsync(
        DeactivateWorkingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var workingHours = await _db.WorkingHours.SingleOrDefaultAsync(
            hours => hours.Id == request.Id && hours.DoctorId == request.DoctorId,
            cancellationToken);
        if (workingHours is null)
        {
            return Result.Failure(
                Error.NotFound("working_hours_not_found", "Working hours were not found."));
        }

        if (!workingHours.IsActive)
        {
            return Result.Success();
        }

        var candidate = new WorkingHoursEntity
        {
            Id = workingHours.Id,
            DoctorId = workingHours.DoctorId,
            DayOfWeek = workingHours.DayOfWeek,
            StartTime = workingHours.StartTime,
            EndTime = workingHours.EndTime,
            IsActive = false,
        };
        var affectedBookings = await _scheduleConflicts.FindForWorkingHoursAsync(
            candidate.DoctorId,
            candidate,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result.Failure(ScheduleConflictErrors.From(affectedBookings));
        }

        workingHours.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
