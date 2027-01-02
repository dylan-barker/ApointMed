using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.CreateScheduleException;

public sealed class CreateScheduleExceptionHandler
    : IRequestHandler<CreateScheduleExceptionRequest, Result<ScheduleExceptionResponse>>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public CreateScheduleExceptionHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result<ScheduleExceptionResponse>> HandleAsync(
        CreateScheduleExceptionRequest request,
        CancellationToken cancellationToken)
    {
        var doctorExists = await _db.Doctors
            .AsNoTracking()
            .AnyAsync(doctor => doctor.Id == request.DoctorId, cancellationToken);
        if (!doctorExists)
        {
            return Result<ScheduleExceptionResponse>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        if (await _db.ScheduleExceptions.AnyAsync(
                exception => exception.DoctorId == request.DoctorId && exception.Date == request.Date,
                cancellationToken))
        {
            return Result<ScheduleExceptionResponse>.Failure(
                Error.Conflict(
                    "schedule_exception_already_exists",
                    "A schedule exception already exists for this doctor and date."));
        }

        var scheduleException = new ScheduleException
        {
            DoctorId = request.DoctorId,
            Date = request.Date,
            IsAvailable = request.IsAvailable,
            StartTime = request.IsAvailable ? request.StartTime : null,
            EndTime = request.IsAvailable ? request.EndTime : null,
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
        };

        var affectedBookings = await _scheduleConflicts.FindForScheduleExceptionAsync(
            scheduleException.DoctorId,
            scheduleException,
            previousDate: null,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result<ScheduleExceptionResponse>.Failure(
                ScheduleConflictErrors.From(affectedBookings));
        }

        _db.ScheduleExceptions.Add(scheduleException);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<ScheduleExceptionResponse>.Success(
            AvailabilityResponseFactory.ToResponse(scheduleException));
    }
}
