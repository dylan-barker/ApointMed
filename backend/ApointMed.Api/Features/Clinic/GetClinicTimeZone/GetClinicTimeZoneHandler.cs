using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Clinic.GetClinicTimeZone;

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
