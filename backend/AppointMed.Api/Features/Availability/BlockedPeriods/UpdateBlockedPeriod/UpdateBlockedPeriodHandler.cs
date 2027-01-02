using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.UpdateBlockedPeriod;

public sealed class UpdateBlockedPeriodHandler
    : IRequestHandler<UpdateBlockedPeriodRequest, Result<BlockedPeriodResponse>>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public UpdateBlockedPeriodHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result<BlockedPeriodResponse>> HandleAsync(
        UpdateBlockedPeriodRequest request,
        CancellationToken cancellationToken)
    {
        var blockedPeriod = await _db.BlockedPeriods.SingleOrDefaultAsync(
            period => period.Id == request.Id && period.DoctorId == request.DoctorId,
            cancellationToken);
        if (blockedPeriod is null)
        {
            return Result<BlockedPeriodResponse>.Failure(
                Error.NotFound("blocked_period_not_found", "Blocked period was not found."));
        }

        var candidate = new BlockedPeriod
        {
            Id = blockedPeriod.Id,
            DoctorId = blockedPeriod.DoctorId,
            StartDateTimeUtc = request.StartDateTimeUtc.UtcDateTime,
            EndDateTimeUtc = request.EndDateTimeUtc.UtcDateTime,
            Reason = request.Reason.Trim(),
            IsActive = request.IsActive,
        };

        var affectedBookings = await _scheduleConflicts.FindForBlockedPeriodAsync(
            candidate.DoctorId,
            candidate,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result<BlockedPeriodResponse>.Failure(ScheduleConflictErrors.From(affectedBookings));
        }

        blockedPeriod.StartDateTimeUtc = candidate.StartDateTimeUtc;
        blockedPeriod.EndDateTimeUtc = candidate.EndDateTimeUtc;
        blockedPeriod.Reason = candidate.Reason;
        blockedPeriod.IsActive = candidate.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<BlockedPeriodResponse>.Success(
            AvailabilityResponseFactory.ToResponse(blockedPeriod));
    }
}
