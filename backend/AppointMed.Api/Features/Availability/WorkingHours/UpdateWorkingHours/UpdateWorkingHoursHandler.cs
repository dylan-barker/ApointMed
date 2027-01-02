using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using WorkingHoursEntity = AppointMed.Api.Domain.Entities.WorkingHours;

namespace AppointMed.Api.Features.Availability.WorkingHours.UpdateWorkingHours;

public sealed class UpdateWorkingHoursHandler
    : IRequestHandler<UpdateWorkingHoursRequest, Result<WorkingHoursResponse>>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public UpdateWorkingHoursHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result<WorkingHoursResponse>> HandleAsync(
        UpdateWorkingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var workingHours = await _db.WorkingHours.SingleOrDefaultAsync(
            hours => hours.Id == request.Id && hours.DoctorId == request.DoctorId,
            cancellationToken);
        if (workingHours is null)
        {
            return Result<WorkingHoursResponse>.Failure(
                Error.NotFound("working_hours_not_found", "Working hours were not found."));
        }

        if (request.IsActive)
        {
            var overlaps = await _db.WorkingHours.AnyAsync(
                hours => hours.Id != workingHours.Id &&
                         hours.DoctorId == workingHours.DoctorId &&
                         hours.IsActive &&
                         hours.DayOfWeek == request.DayOfWeek &&
                         hours.StartTime < request.EndTime &&
                         hours.EndTime > request.StartTime,
                cancellationToken);
            if (overlaps)
            {
                return Result<WorkingHoursResponse>.Failure(
                    Error.Conflict(
                        "working_hours_overlap",
                        "The working hours overlap another active period on the same day."));
            }
        }

        var candidate = new WorkingHoursEntity
        {
            Id = workingHours.Id,
            DoctorId = workingHours.DoctorId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            IsActive = request.IsActive,
        };

        var affectedBookings = await _scheduleConflicts.FindForWorkingHoursAsync(
            workingHours.DoctorId,
            candidate,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result<WorkingHoursResponse>.Failure(ScheduleConflictErrors.From(affectedBookings));
        }

        workingHours.DayOfWeek = candidate.DayOfWeek;
        workingHours.StartTime = candidate.StartTime;
        workingHours.EndTime = candidate.EndTime;
        workingHours.IsActive = candidate.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<WorkingHoursResponse>.Success(AvailabilityResponseFactory.ToResponse(workingHours));
    }
}
