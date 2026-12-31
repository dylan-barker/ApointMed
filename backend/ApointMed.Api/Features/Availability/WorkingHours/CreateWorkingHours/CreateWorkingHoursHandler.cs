using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using WorkingHoursEntity = ApointMed.Api.Domain.Entities.WorkingHours;

namespace ApointMed.Api.Features.Availability.WorkingHours.CreateWorkingHours;

public sealed class CreateWorkingHoursHandler
    : IRequestHandler<CreateWorkingHoursRequest, Result<WorkingHoursResponse>>
{
    private readonly AppDbContext _db;

    public CreateWorkingHoursHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<WorkingHoursResponse>> HandleAsync(
        CreateWorkingHoursRequest request,
        CancellationToken cancellationToken)
    {
        var doctorExists = await _db.Doctors
            .AsNoTracking()
            .AnyAsync(doctor => doctor.Id == request.DoctorId, cancellationToken);
        if (!doctorExists)
        {
            return Result<WorkingHoursResponse>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var overlaps = await _db.WorkingHours.AnyAsync(
            hours => hours.DoctorId == request.DoctorId &&
                     hours.IsActive &&
                     hours.DayOfWeek == request.DayOfWeek &&
                     hours.StartTime < request.EndTime &&
                     hours.EndTime > request.StartTime,
            cancellationToken);
        if (overlaps)
        {
            return Result<WorkingHoursResponse>.Failure(
                Error.Conflict(
                    "working_hours_overlap",
                    "The working hours overlap another active period on the same day."));
        }

        var workingHours = new WorkingHoursEntity
        {
            DoctorId = request.DoctorId,
            DayOfWeek = request.DayOfWeek,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            IsActive = true,
        };

        _db.WorkingHours.Add(workingHours);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<WorkingHoursResponse>.Success(AvailabilityResponseFactory.ToResponse(workingHours));
    }
}
