using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Availability.WorkingHours.CreateWorkingHours;

public sealed record CreateWorkingHoursRequest
{
    [JsonIgnore]
    public Guid DoctorId { get; init; }

    public DayOfWeek DayOfWeek { get; init; }

    public TimeOnly StartTime { get; init; }

    public TimeOnly EndTime { get; init; }
}
