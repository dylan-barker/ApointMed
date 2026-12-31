using ApointMed.Api.Common.Results;

namespace ApointMed.Api.Infrastructure.Availability;

public interface IAvailabilityService
{
    Task<Result<AvailabilitySchedule>> GetScheduleAsync(AvailabilityQuery query, CancellationToken cancellationToken);
}
