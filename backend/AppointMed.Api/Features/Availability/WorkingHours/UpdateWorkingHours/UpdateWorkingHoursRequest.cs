using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Availability.WorkingHours.UpdateWorkingHours;

public sealed record UpdateWorkingHoursRequest
{
    [JsonIgnore]
    public Guid DoctorId { get; init; }

    [JsonIgnore]
    public Guid Id { get; init; }

    public DayOfWeek DayOfWeek { get; init; }

    public TimeOnly StartTime { get; init; }

    public TimeOnly EndTime { get; init; }

    public bool IsActive { get; init; } = true;
}
