using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.CreateBlockedPeriod;

public sealed record CreateBlockedPeriodRequest
{
    [JsonIgnore]
    public Guid DoctorId { get; init; }

    public DateTimeOffset StartDateTimeUtc { get; init; }

    public DateTimeOffset EndDateTimeUtc { get; init; }

    public string Reason { get; init; } = string.Empty;
}
