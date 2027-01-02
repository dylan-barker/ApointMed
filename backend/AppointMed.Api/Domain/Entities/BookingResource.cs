namespace AppointMed.Api.Domain.Entities;

public sealed class BookingResource
{
    public Guid BookingId { get; set; }

    public Booking Booking { get; set; } = null!;

    public Guid ResourceId { get; set; }

    public Resource Resource { get; set; } = null!;

    public int CapacityUnit { get; set; }

    public DateTime StartDateTimeUtc { get; set; }

    public DateTime EndDateTimeUtc { get; set; }
}
