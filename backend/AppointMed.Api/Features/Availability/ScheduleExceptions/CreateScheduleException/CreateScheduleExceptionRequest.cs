using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.CreateScheduleException;

public sealed record CreateScheduleExceptionRequest
{
    [JsonIgnore]
    public Guid DoctorId { get; init; }

    public DateOnly Date { get; init; }

    public bool IsAvailable { get; init; }

    public TimeOnly? StartTime { get; init; }

    public TimeOnly? EndTime { get; init; }

    public string? Reason { get; init; }
}
