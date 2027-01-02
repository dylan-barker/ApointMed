using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Domain.Entities;

public sealed class Booking : AuditableEntity
{
    private static readonly HashSet<(BookingStatus From, BookingStatus To)> AllowedTransitions =
    [
        (BookingStatus.Pending, BookingStatus.Confirmed),
        (BookingStatus.Pending, BookingStatus.Cancelled),
        (BookingStatus.Confirmed, BookingStatus.Pending),
        (BookingStatus.Confirmed, BookingStatus.Cancelled),
        (BookingStatus.Confirmed, BookingStatus.Completed),
        (BookingStatus.Confirmed, BookingStatus.NoShow),
    ];

    public Guid CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public Guid ServiceId { get; set; }

    public Service Service { get; set; } = null!;

    public DateTime StartDateTimeUtc { get; set; }

    public DateTime EndDateTimeUtc { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Pending;

    public string? Notes { get; set; }

    public decimal PriceAtBooking { get; set; }

    public int DoctorCapacityUnit { get; set; } = 1;

    public DateTime? PendingExpiresAtUtc { get; set; }

    public CancellationReason? CancellationReason { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    public ICollection<BookingResource> Resources { get; set; } = new List<BookingResource>();

    public static bool CanTransition(BookingStatus from, BookingStatus to) =>
        AllowedTransitions.Contains((from, to));

    public bool CanTransitionTo(BookingStatus newStatus) => CanTransition(Status, newStatus);

    public void TransitionTo(
        BookingStatus newStatus,
        CancellationReason? cancellationReason = null,
        DateTime? cancelledAtUtc = null)
    {
        if (!CanTransitionTo(newStatus))
        {
            throw new InvalidOperationException(
                $"A booking cannot transition from {Status} to {newStatus}.");
        }

        if (newStatus == BookingStatus.Cancelled)
        {
            if (cancellationReason is null)
            {
                throw new InvalidOperationException("A cancellation reason is required when cancelling a booking.");
            }

            CancellationReason = cancellationReason;
            CancelledAtUtc = cancelledAtUtc ?? DateTime.UtcNow;
        }
        else
        {
            if (cancellationReason is not null)
            {
                throw new InvalidOperationException(
                    "A cancellation reason can only be supplied when cancelling a booking.");
            }

            CancellationReason = null;
            CancelledAtUtc = null;
        }

        Status = newStatus;
    }
}
