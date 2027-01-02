using System.Text.Json;
using System.Text.Json.Serialization;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Infrastructure.Bookings;

public sealed record BookingResourceSnapshot(
    Guid ResourceId,
    int CapacityUnit,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc);

public sealed record BookingSnapshot(
    Guid Id,
    Guid CustomerId,
    Guid DoctorId,
    Guid ServiceId,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    BookingStatus Status,
    string? Notes,
    decimal PriceAtBooking,
    int DoctorCapacityUnit,
    DateTime? PendingExpiresAtUtc,
    CancellationReason? CancellationReason,
    DateTime? CancelledAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<BookingResourceSnapshot> Resources);

public static class BookingSnapshotFactory
{
    public static BookingSnapshot Create(Booking booking, IEnumerable<BookingResource> resources) =>
        new(
            booking.Id,
            booking.CustomerId,
            booking.DoctorId,
            booking.ServiceId,
            booking.StartDateTimeUtc,
            booking.EndDateTimeUtc,
            booking.Status,
            booking.Notes,
            booking.PriceAtBooking,
            booking.DoctorCapacityUnit,
            booking.PendingExpiresAtUtc,
            booking.CancellationReason,
            booking.CancelledAtUtc,
            booking.CreatedAtUtc,
            booking.UpdatedAtUtc,
            resources
                .OrderBy(resource => resource.ResourceId)
                .ThenBy(resource => resource.CapacityUnit)
                .Select(resource => new BookingResourceSnapshot(
                    resource.ResourceId,
                    resource.CapacityUnit,
                    resource.StartDateTimeUtc,
                    resource.EndDateTimeUtc))
                .ToArray());
}

public static class BookingSnapshotJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Serialize(BookingSnapshot snapshot) =>
        JsonSerializer.Serialize(snapshot, Options);

    public static BookingSnapshot? Deserialize(string json) =>
        JsonSerializer.Deserialize<BookingSnapshot>(json, Options);
}
