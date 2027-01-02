using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.DeactivateBlockedPeriod;

public sealed class DeactivateBlockedPeriodHandler
    : IRequestHandler<DeactivateBlockedPeriodRequest, Result>
{
    private readonly AppDbContext _db;

    public DeactivateBlockedPeriodHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result> HandleAsync(
        DeactivateBlockedPeriodRequest request,
        CancellationToken cancellationToken)
    {
        var blockedPeriod = await _db.BlockedPeriods.SingleOrDefaultAsync(
            period => period.Id == request.Id && period.DoctorId == request.DoctorId,
            cancellationToken);
        if (blockedPeriod is null)
        {
            return Result.Failure(
                Error.NotFound("blocked_period_not_found", "Blocked period was not found."));
        }

        if (blockedPeriod.IsActive)
        {
            blockedPeriod.IsActive = false;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
