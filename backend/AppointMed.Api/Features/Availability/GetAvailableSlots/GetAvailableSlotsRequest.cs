namespace AppointMed.Api.Features.Availability.GetAvailableSlots;

public sealed class GetAvailableSlotsRequest
{
    public Guid DoctorId { get; init; }

    public Guid ServiceId { get; init; }

    public DateOnly Date { get; init; }
}
