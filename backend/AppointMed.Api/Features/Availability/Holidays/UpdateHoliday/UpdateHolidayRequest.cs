using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Availability.Holidays.UpdateHoliday;

public sealed record UpdateHolidayRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public DateOnly Date { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsActive { get; init; } = true;
}
