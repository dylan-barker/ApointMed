using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.Holidays.ListHolidays;

public sealed class ListHolidaysHandler
    : IRequestHandler<ListHolidaysRequest, Result<IReadOnlyList<HolidayResponse>>>
{
    private readonly AppDbContext _db;

    public ListHolidaysHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<IReadOnlyList<HolidayResponse>>> HandleAsync(
        ListHolidaysRequest request,
        CancellationToken cancellationToken)
    {
        var query = _db.Holidays.AsNoTracking().AsQueryable();

        if (request.From is not null)
        {
            query = query.Where(holiday => holiday.Date >= request.From.Value);
        }

        if (request.To is not null)
        {
            query = query.Where(holiday => holiday.Date <= request.To.Value);
        }

        if (request.IsActive is not null)
        {
            query = query.Where(holiday => holiday.IsActive == request.IsActive.Value);
        }

        var holidays = await query
            .OrderBy(holiday => holiday.Date)
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<HolidayResponse>>.Success(
            holidays.Select(AvailabilityResponseFactory.ToResponse).ToArray());
    }
}
