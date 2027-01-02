namespace AppointMed.Api.Features.Availability.Holidays.ListHolidays;

public sealed class ListHolidaysRequest
{
    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    public bool? IsActive { get; init; }
}
