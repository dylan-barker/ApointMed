using System.Text.Json.Serialization;
using ApointMed.Api.Domain.Enums;

namespace ApointMed.Api.Features.Bookings.CancelBooking;

public sealed record CancelBookingRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public CancellationReason? Reason { get; init; }
}
