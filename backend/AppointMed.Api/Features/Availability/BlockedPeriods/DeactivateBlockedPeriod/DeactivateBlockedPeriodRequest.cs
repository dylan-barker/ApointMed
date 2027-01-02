namespace AppointMed.Api.Features.Availability.BlockedPeriods.DeactivateBlockedPeriod;

public sealed record DeactivateBlockedPeriodRequest
{
    public Guid DoctorId { get; init; }

    public Guid Id { get; init; }
}
