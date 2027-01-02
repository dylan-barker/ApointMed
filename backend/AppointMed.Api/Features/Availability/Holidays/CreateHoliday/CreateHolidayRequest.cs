namespace AppointMed.Api.Features.Availability.Holidays.CreateHoliday;

public sealed record CreateHolidayRequest
{
    public DateOnly Date { get; init; }

    public string Name { get; init; } = string.Empty;
}
