using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.Holidays.DeactivateHoliday;

public sealed class DeactivateHolidayHandler : IRequestHandler<DeactivateHolidayRequest, Result>
{
    private readonly AppDbContext _db;

    public DeactivateHolidayHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result> HandleAsync(
        DeactivateHolidayRequest request,
        CancellationToken cancellationToken)
    {
        var holiday = await _db.Holidays.SingleOrDefaultAsync(
            candidate => candidate.Id == request.Id,
            cancellationToken);
        if (holiday is null)
        {
            return Result.Failure(Error.NotFound("holiday_not_found", "Holiday was not found."));
        }

        if (holiday.IsActive)
        {
            holiday.IsActive = false;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
