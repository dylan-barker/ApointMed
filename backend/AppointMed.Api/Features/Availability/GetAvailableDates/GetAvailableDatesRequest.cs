namespace AppointMed.Api.Features.Availability.GetAvailableDates;

public sealed class GetAvailableDatesRequest
{
    public Guid DoctorId { get; init; }

    public Guid ServiceId { get; init; }

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }
}
