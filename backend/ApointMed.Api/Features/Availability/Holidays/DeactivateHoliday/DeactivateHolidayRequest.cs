namespace ApointMed.Api.Features.Availability.Holidays.DeactivateHoliday;

public sealed record DeactivateHolidayRequest
{
    public Guid Id { get; init; }
}
