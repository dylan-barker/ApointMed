using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using Xunit;

namespace AppointMed.Tests.Unit;

public class BookingTransitionTests
{
    [Theory]
    [InlineData(BookingStatus.Pending, BookingStatus.Pending, false)]
    [InlineData(BookingStatus.Pending, BookingStatus.Confirmed, true)]
    [InlineData(BookingStatus.Pending, BookingStatus.Cancelled, true)]
    [InlineData(BookingStatus.Pending, BookingStatus.Completed, false)]
    [InlineData(BookingStatus.Pending, BookingStatus.NoShow, false)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Pending, true)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Confirmed, false)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Cancelled, true)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Completed, true)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.NoShow, true)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Pending, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Confirmed, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Completed, false)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.NoShow, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Pending, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Confirmed, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.Completed, false)]
    [InlineData(BookingStatus.Completed, BookingStatus.NoShow, false)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Pending, false)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Confirmed, false)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Cancelled, false)]
    [InlineData(BookingStatus.NoShow, BookingStatus.Completed, false)]
    [InlineData(BookingStatus.NoShow, BookingStatus.NoShow, false)]
    public void Transition_ClassifiesEveryStatusPair(
        BookingStatus from,
        BookingStatus to,
        bool expectedAllowed)
    {
        var booking = CreateBooking(from);
        var cancelledAtUtc = new DateTime(2030, 1, 10, 8, 0, 0, DateTimeKind.Utc);
        var cancellationReason = to == BookingStatus.Cancelled
            ? CancellationReason.PatientRequest
            : (CancellationReason?)null;

        Assert.Equal(expectedAllowed, Booking.CanTransition(from, to));
        Assert.Equal(expectedAllowed, booking.CanTransitionTo(to));

        if (expectedAllowed)
        {
            booking.TransitionTo(to, cancellationReason, cancelledAtUtc);

            Assert.Equal(to, booking.Status);
            if (to == BookingStatus.Cancelled)
            {
                Assert.Equal(CancellationReason.PatientRequest, booking.CancellationReason);
                Assert.Equal(cancelledAtUtc, booking.CancelledAtUtc);
            }
            else
            {
                Assert.Null(booking.CancellationReason);
                Assert.Null(booking.CancelledAtUtc);
            }
        }
        else
        {
            Assert.Throws<InvalidOperationException>(
                () => booking.TransitionTo(to, cancellationReason, cancelledAtUtc));
            Assert.Equal(from, booking.Status);
        }
    }

    [Fact]
    public void Cancelling_RequiresAReason()
    {
        var booking = CreateBooking(BookingStatus.Pending);

        var exception = Assert.Throws<InvalidOperationException>(
            () => booking.TransitionTo(BookingStatus.Cancelled));

        Assert.Contains("cancellation reason", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public void NonCancellationTransition_RejectsACancellationReason()
    {
        var booking = CreateBooking(BookingStatus.Pending);

        Assert.Throws<InvalidOperationException>(
            () => booking.TransitionTo(BookingStatus.Confirmed, CancellationReason.PatientRequest));
        Assert.Equal(BookingStatus.Pending, booking.Status);
    }

    [Fact]
    public void Cancelling_WithoutATimestamp_UsesTheCurrentUtcTime()
    {
        var booking = CreateBooking(BookingStatus.Pending);
        var before = DateTime.UtcNow;

        booking.TransitionTo(BookingStatus.Cancelled, CancellationReason.Expired);

        var after = DateTime.UtcNow;
        Assert.NotNull(booking.CancelledAtUtc);
        Assert.InRange(booking.CancelledAtUtc.Value, before, after);
    }

    private static Booking CreateBooking(BookingStatus status)
    {
        var booking = new Booking
        {
            CustomerId = Guid.NewGuid(),
            DoctorId = Guid.NewGuid(),
            ServiceId = Guid.NewGuid(),
            StartDateTimeUtc = new DateTime(2030, 1, 15, 9, 0, 0, DateTimeKind.Utc),
            EndDateTimeUtc = new DateTime(2030, 1, 15, 9, 30, 0, DateTimeKind.Utc),
            Status = status,
            PriceAtBooking = 500m,
            PendingExpiresAtUtc = status == BookingStatus.Pending
                ? new DateTime(2030, 1, 15, 7, 0, 0, DateTimeKind.Utc)
                : null,
            CancellationReason = status == BookingStatus.Cancelled
                ? CancellationReason.Other
                : null,
            CancelledAtUtc = status == BookingStatus.Cancelled
                ? new DateTime(2030, 1, 10, 8, 0, 0, DateTimeKind.Utc)
                : null,
        };

        return booking;
    }
}
