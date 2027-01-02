using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.UpdateScheduleException;

public sealed class UpdateScheduleExceptionHandler
    : IRequestHandler<UpdateScheduleExceptionRequest, Result<ScheduleExceptionResponse>>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public UpdateScheduleExceptionHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result<ScheduleExceptionResponse>> HandleAsync(
        UpdateScheduleExceptionRequest request,
        CancellationToken cancellationToken)
    {
        var scheduleException = await _db.ScheduleExceptions.SingleOrDefaultAsync(
            exception => exception.Id == request.Id && exception.DoctorId == request.DoctorId,
            cancellationToken);
        if (scheduleException is null)
        {
            return Result<ScheduleExceptionResponse>.Failure(
                Error.NotFound("schedule_exception_not_found", "Schedule exception was not found."));
        }

        if (await _db.ScheduleExceptions.AnyAsync(
                exception => exception.Id != scheduleException.Id &&
                             exception.DoctorId == scheduleException.DoctorId &&
                             exception.Date == request.Date,
                cancellationToken))
        {
            return Result<ScheduleExceptionResponse>.Failure(
                Error.Conflict(
                    "schedule_exception_already_exists",
                    "A schedule exception already exists for this doctor and date."));
        }

        var candidate = new ScheduleException
        {
            Id = scheduleException.Id,
            DoctorId = scheduleException.DoctorId,
            Date = request.Date,
            IsAvailable = request.IsAvailable,
            StartTime = request.IsAvailable ? request.StartTime : null,
            EndTime = request.IsAvailable ? request.EndTime : null,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
        };

        var affectedBookings = await _scheduleConflicts.FindForScheduleExceptionAsync(
            candidate.DoctorId,
            candidate,
            scheduleException.Date,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result<ScheduleExceptionResponse>.Failure(
                ScheduleConflictErrors.From(affectedBookings));
        }

        scheduleException.Date = candidate.Date;
        scheduleException.IsAvailable = candidate.IsAvailable;
        scheduleException.StartTime = candidate.StartTime;
        scheduleException.EndTime = candidate.EndTime;
        scheduleException.Reason = candidate.Reason;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<ScheduleExceptionResponse>.Success(
            AvailabilityResponseFactory.ToResponse(scheduleException));
    }
}
