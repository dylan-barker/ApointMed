using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.CreateBlockedPeriod;

public sealed class CreateBlockedPeriodHandler
    : IRequestHandler<CreateBlockedPeriodRequest, Result<BlockedPeriodResponse>>
{
    private readonly AppDbContext _db;
    private readonly IScheduleConflictService _scheduleConflicts;

    public CreateBlockedPeriodHandler(AppDbContext db, IScheduleConflictService scheduleConflicts)
    {
        _db = db;
        _scheduleConflicts = scheduleConflicts;
    }

    public async Task<Result<BlockedPeriodResponse>> HandleAsync(
        CreateBlockedPeriodRequest request,
        CancellationToken cancellationToken)
    {
        var doctorExists = await _db.Doctors
            .AsNoTracking()
            .AnyAsync(doctor => doctor.Id == request.DoctorId, cancellationToken);
        if (!doctorExists)
        {
            return Result<BlockedPeriodResponse>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var blockedPeriod = new BlockedPeriod
        {
            DoctorId = request.DoctorId,
            StartDateTimeUtc = request.StartDateTimeUtc.UtcDateTime,
            EndDateTimeUtc = request.EndDateTimeUtc.UtcDateTime,
            Reason = request.Reason.Trim(),
            IsActive = true,
        };

        var affectedBookings = await _scheduleConflicts.FindForBlockedPeriodAsync(
            blockedPeriod.DoctorId,
            blockedPeriod,
            cancellationToken);
        if (affectedBookings.Count > 0)
        {
            return Result<BlockedPeriodResponse>.Failure(ScheduleConflictErrors.From(affectedBookings));
        }

        _db.BlockedPeriods.Add(blockedPeriod);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<BlockedPeriodResponse>.Success(
            AvailabilityResponseFactory.ToResponse(blockedPeriod));
    }
}
