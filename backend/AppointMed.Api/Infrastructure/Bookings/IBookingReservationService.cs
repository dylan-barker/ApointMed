using AppointMed.Api.Common.Results;

namespace AppointMed.Api.Infrastructure.Bookings;

public sealed record CreateBookingReservation(
    Guid UserId,
    string IdempotencyKey,
    Guid CustomerId,
    Guid DoctorId,
    Guid ServiceId,
    DateTime StartDateTimeUtc,
    string? Notes);

public sealed record RescheduleBookingReservation(
    Guid BookingId,
    Guid DoctorId,
    Guid ServiceId,
    DateTime StartDateTimeUtc,
    string? Notes);

public interface IBookingReservationService
{
    Task<Result<BookingSnapshot>> CreateAsync(
        CreateBookingReservation request,
        CancellationToken cancellationToken);

    Task<Result<BookingSnapshot>> RescheduleAsync(
        RescheduleBookingReservation request,
        CancellationToken cancellationToken);
}
