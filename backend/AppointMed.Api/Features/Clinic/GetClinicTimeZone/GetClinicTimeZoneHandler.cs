using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Clinic.GetClinicTimeZone;

public sealed class GetClinicTimeZoneHandler
    : IRequestHandler<GetClinicTimeZoneRequest, Result<ClinicTimeZoneResponse>>
{
    private readonly AppDbContext _db;

    public GetClinicTimeZoneHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ClinicTimeZoneResponse>> HandleAsync(
        GetClinicTimeZoneRequest request,
        CancellationToken cancellationToken)
    {
        var timeZoneId = await _db.BookingPolicies
            .AsNoTracking()
            .Where(policy => policy.Id == Domain.Entities.BookingPolicy.SingletonId)
            .Select(policy => policy.ClinicTimeZoneId)
            .SingleOrDefaultAsync(cancellationToken);

        return timeZoneId is null
            ? Result<ClinicTimeZoneResponse>.Failure(
                Error.NotFound("clinic_policy_not_found", "Clinic booking policy is not configured."))
            : Result<ClinicTimeZoneResponse>.Success(new ClinicTimeZoneResponse(timeZoneId));
    }
}
