using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.ListScheduleExceptions;

public sealed class ListScheduleExceptionsHandler
    : IRequestHandler<ListScheduleExceptionsRequest, Result<IReadOnlyList<ScheduleExceptionResponse>>>
{
    private readonly AppDbContext _db;

    public ListScheduleExceptionsHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<IReadOnlyList<ScheduleExceptionResponse>>> HandleAsync(
        ListScheduleExceptionsRequest request,
        CancellationToken cancellationToken)
    {
        var doctorExists = await _db.Doctors
            .AsNoTracking()
            .AnyAsync(doctor => doctor.Id == request.DoctorId, cancellationToken);
        if (!doctorExists)
        {
            return Result<IReadOnlyList<ScheduleExceptionResponse>>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var query = _db.ScheduleExceptions
            .AsNoTracking()
            .Where(exception => exception.DoctorId == request.DoctorId);

        if (request.From is not null)
        {
            query = query.Where(exception => exception.Date >= request.From.Value);
        }

        if (request.To is not null)
        {
            query = query.Where(exception => exception.Date <= request.To.Value);
        }

        var exceptions = await query
            .OrderBy(exception => exception.Date)
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<ScheduleExceptionResponse>>.Success(
            exceptions.Select(AvailabilityResponseFactory.ToResponse).ToArray());
    }
}
