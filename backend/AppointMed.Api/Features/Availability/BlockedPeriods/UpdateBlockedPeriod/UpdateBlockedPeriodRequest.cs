using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.UpdateBlockedPeriod;

public sealed record UpdateBlockedPeriodRequest
{
    [JsonIgnore]
    public Guid DoctorId { get; init; }

    [JsonIgnore]
    public Guid Id { get; init; }

    public DateTimeOffset StartDateTimeUtc { get; init; }

    public DateTimeOffset EndDateTimeUtc { get; init; }

    public string Reason { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}
