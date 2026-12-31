using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Availability.WorkingHours.ListWorkingHours;

public sealed class ListWorkingHoursHandler
    : IRequestHandler<ListWorkingHoursRequest, Result<IReadOnlyList<WorkingHoursResponse>>>
{
    private readonly AppDbContext _db;

    public ListWorkingHoursHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<IReadOnlyList<WorkingHoursResponse>>> HandleAsync(
        ListWorkingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var doctorExists = await _db.Doctors
            .AsNoTracking()
            .AnyAsync(doctor => doctor.Id == request.DoctorId, cancellationToken);
        if (!doctorExists)
        {
            return Result<IReadOnlyList<WorkingHoursResponse>>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var workingHours = await _db.WorkingHours
            .AsNoTracking()
            .Where(hours => hours.DoctorId == request.DoctorId)
            .OrderBy(hours => hours.DayOfWeek)
            .ThenBy(hours => hours.StartTime)
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<WorkingHoursResponse>>.Success(
            workingHours.Select(AvailabilityResponseFactory.ToResponse).ToArray());
    }
}
