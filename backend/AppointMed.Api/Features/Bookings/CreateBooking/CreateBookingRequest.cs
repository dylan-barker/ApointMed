using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Bookings.CreateBooking;

public sealed record CreateBookingRequest
{
    public Guid? CustomerId { get; init; }

    public Guid DoctorId { get; init; }

    public Guid ServiceId { get; init; }

    public DateTimeOffset StartDateTimeUtc { get; init; }

    public string? Notes { get; init; }

    [JsonIgnore]
    public string IdempotencyKey { get; init; } = string.Empty;
}
