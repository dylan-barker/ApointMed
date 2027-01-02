using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.DeleteScheduleException;

public sealed class DeleteScheduleExceptionHandler : IRequestHandler<DeleteScheduleExceptionRequest, Result>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public DeleteScheduleExceptionHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result> HandleAsync(
        DeleteScheduleExceptionRequest request,
        CancellationToken cancellationToken)
    {
        var scheduleException = await _db.ScheduleExceptions.SingleOrDefaultAsync(
            exception => exception.Id == request.Id && exception.DoctorId == request.DoctorId,
            cancellationToken);
        if (scheduleException is null)
        {
            return Result.Failure(
                Error.NotFound("schedule_exception_not_found", "Schedule exception was not found."));
        }

        if (scheduleException.IsAvailable)
        {
            var affectedBookings = await _scheduleConflicts.FindForScheduleExceptionRemovalAsync(
                scheduleException.DoctorId,
                scheduleException.Id,
                scheduleException.Date,
                cancellationToken);
            if (affectedBookings.Count > 0)
            {
                return Result.Failure(ScheduleConflictErrors.From(affectedBookings));
            }
        }

        _db.ScheduleExceptions.Remove(scheduleException);
        await _db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
