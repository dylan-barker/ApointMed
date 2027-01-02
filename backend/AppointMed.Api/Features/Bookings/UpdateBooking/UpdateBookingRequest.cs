using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Bookings.UpdateBooking;

public sealed record UpdateBookingRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public Guid? DoctorId { get; init; }

    public Guid? ServiceId { get; init; }

    public DateTimeOffset? StartDateTimeUtc { get; init; }

    public string? Notes { get; init; }
}
