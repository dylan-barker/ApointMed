using System.Text.Json.Serialization;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Features.Bookings.CancelBooking;

public sealed record CancelBookingRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public CancellationReason? Reason { get; init; }
}
