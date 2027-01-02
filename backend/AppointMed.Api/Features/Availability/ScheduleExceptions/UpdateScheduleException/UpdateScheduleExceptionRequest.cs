using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.UpdateScheduleException;

public sealed record UpdateScheduleExceptionRequest
{
    [JsonIgnore]
    public Guid DoctorId { get; init; }

    [JsonIgnore]
    public Guid Id { get; init; }

    public DateOnly Date { get; init; }

    public bool IsAvailable { get; init; }

    public TimeOnly? StartTime { get; init; }

    public TimeOnly? EndTime { get; init; }

    public string? Reason { get; init; }
}
