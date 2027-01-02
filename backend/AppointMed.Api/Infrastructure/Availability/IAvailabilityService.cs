using AppointMed.Api.Common.Results;

namespace AppointMed.Api.Infrastructure.Availability;

public interface IAvailabilityService
{
    Task<Result<AvailabilitySchedule>> GetScheduleAsync(AvailabilityQuery query, CancellationToken cancellationToken);
}
