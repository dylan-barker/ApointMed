using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.Holidays.UpdateHoliday;

public sealed class UpdateHolidayHandler : IRequestHandler<UpdateHolidayRequest, Result<HolidayResponse>>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public UpdateHolidayHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result<HolidayResponse>> HandleAsync(
        UpdateHolidayRequest request,
        CancellationToken cancellationToken)
    {
        var holiday = await _db.Holidays.SingleOrDefaultAsync(
            candidate => candidate.Id == request.Id,
            cancellationToken);
        if (holiday is null)
        {
            return Result<HolidayResponse>.Failure(
                Error.NotFound("holiday_not_found", "Holiday was not found."));
        }

        if (await _db.Holidays.AnyAsync(
                candidate => candidate.Id != holiday.Id && candidate.Date == request.Date,
                cancellationToken))
        {
            return Result<HolidayResponse>.Failure(
                Error.Conflict("holiday_already_exists", "A holiday already exists for this date."));
        }

        var affectedBookings = await _scheduleConflicts.FindForHolidayAsync(
            request.Date,
            request.IsActive,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result<HolidayResponse>.Failure(ScheduleConflictErrors.From(affectedBookings));
        }

        holiday.Date = request.Date;
        holiday.Name = request.Name.Trim();
        holiday.IsActive = request.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<HolidayResponse>.Success(AvailabilityResponseFactory.ToResponse(holiday));
    }
}
