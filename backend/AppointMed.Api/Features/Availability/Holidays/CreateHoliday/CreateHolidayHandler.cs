using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.Holidays.CreateHoliday;

public sealed class CreateHolidayHandler : IRequestHandler<CreateHolidayRequest, Result<HolidayResponse>>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public CreateHolidayHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result<HolidayResponse>> HandleAsync(
        CreateHolidayRequest request,
        CancellationToken cancellationToken)
    {
        if (await _db.Holidays.AnyAsync(holiday => holiday.Date == request.Date, cancellationToken))
        {
            return Result<HolidayResponse>.Failure(
                Error.Conflict("holiday_already_exists", "A holiday already exists for this date."));
        }

        var affectedBookings = await _scheduleConflicts.FindForHolidayAsync(
            request.Date,
            active: true,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result<HolidayResponse>.Failure(ScheduleConflictErrors.From(affectedBookings));
        }

        var holiday = new Holiday
        {
            Date = request.Date,
            Name = request.Name.Trim(),
            IsActive = true,
        };

        _db.Holidays.Add(holiday);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<HolidayResponse>.Success(AvailabilityResponseFactory.ToResponse(holiday));
    }
}
