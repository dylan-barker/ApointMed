using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.ListBlockedPeriods;

public sealed class ListBlockedPeriodsHandler
    : IRequestHandler<ListBlockedPeriodsRequest, Result<IReadOnlyList<BlockedPeriodResponse>>>
{
    private readonly AppDbContext _db;

    public ListBlockedPeriodsHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<IReadOnlyList<BlockedPeriodResponse>>> HandleAsync(
        ListBlockedPeriodsRequest request,
        CancellationToken cancellationToken)
    {
        var doctorExists = await _db.Doctors
            .AsNoTracking()
            .AnyAsync(doctor => doctor.Id == request.DoctorId, cancellationToken);
        if (!doctorExists)
        {
            return Result<IReadOnlyList<BlockedPeriodResponse>>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var query = _db.BlockedPeriods
            .AsNoTracking()
            .Where(period => period.DoctorId == request.DoctorId);

        if (request.FromUtc is not null)
        {
            var fromUtc = request.FromUtc.Value.UtcDateTime;
            query = query.Where(period => period.EndDateTimeUtc > fromUtc);
        }

        if (request.ToUtc is not null)
        {
            var toUtc = request.ToUtc.Value.UtcDateTime;
            query = query.Where(period => period.StartDateTimeUtc < toUtc);
        }

        if (request.IsActive is not null)
        {
            query = query.Where(period => period.IsActive == request.IsActive.Value);
        }

        var periods = await query
            .OrderBy(period => period.StartDateTimeUtc)
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<BlockedPeriodResponse>>.Success(
            periods.Select(AvailabilityResponseFactory.ToResponse).ToArray());
    }
}
