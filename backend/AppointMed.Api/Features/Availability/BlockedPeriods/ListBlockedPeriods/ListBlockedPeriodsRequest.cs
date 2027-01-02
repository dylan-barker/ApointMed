namespace AppointMed.Api.Features.Availability.BlockedPeriods.ListBlockedPeriods;

public sealed class ListBlockedPeriodsRequest
{
    public Guid DoctorId { get; init; }

    public DateTimeOffset? FromUtc { get; init; }

    public DateTimeOffset? ToUtc { get; init; }

    public bool? IsActive { get; init; }
}
