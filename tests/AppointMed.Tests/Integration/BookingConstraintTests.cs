using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace AppointMed.Tests.Integration;

public class BookingConstraintTests : DatabaseTestBase
{
    private TestGraph _graph = null!;

    public BookingConstraintTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await using var db = CreateContext();
        _graph = await TestData.CreateGraphAsync(db);
    }

    [Theory]
    [InlineData(BookingStatus.Pending, 0)]
    [InlineData(BookingStatus.Confirmed, 1)]
    public async Task ActiveBookingStatuses_BlockTheSameDoctorCapacitySlot(
        BookingStatus firstStatus,
        int dayOffset)
    {
        var start = Slot(dayOffset, 9);
        await SaveBookingAsync(TestData.CreateBooking(_graph, start, firstStatus));

        var conflicting = TestData.CreateBooking(
            _graph,
            start,
            BookingStatus.Pending,
            customerId: _graph.SecondCustomerId);

        var exception = await SaveBookingExpectingFailureAsync(conflicting);

        AssertPostgresError(exception, PostgresErrorCodes.ExclusionViolation, "ex_bookings_doctor_capacity_active");
    }

    [Fact]
    public async Task BackToBackBookings_AreAllowed()
    {
        var start = Slot(2, 9);
        await SaveBookingAsync(TestData.CreateBooking(_graph, start));

        await SaveBookingAsync(TestData.CreateBooking(_graph, start.AddMinutes(30)));
    }

    [Fact]
    public async Task DoctorCapacityAboveOne_AllowsOverlappingBookingsOnDifferentUnits()
    {
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, doctorCapacity: 2);
        var start = Slot(19, 9);

        await SaveBookingAsync(TestData.CreateBooking(graph, start, doctorCapacityUnit: 1));
        await SaveBookingAsync(TestData.CreateBooking(
            graph,
            start,
            doctorCapacityUnit: 2,
            customerId: graph.SecondCustomerId));
    }

    [Fact]
    public async Task SamePatientOverlappingDifferentDoctors_IsRejected()
    {
        var start = Slot(3, 9);
        await SaveBookingAsync(TestData.CreateBooking(_graph, start));

        var conflicting = TestData.CreateBooking(
            _graph,
            start.AddMinutes(15),
            doctorId: _graph.SecondDoctorId);

        var exception = await SaveBookingExpectingFailureAsync(conflicting);

        AssertPostgresError(exception, PostgresErrorCodes.ExclusionViolation, "ex_bookings_customer_active");
    }

    [Theory]
    [InlineData(BookingStatus.Cancelled, 4)]
    [InlineData(BookingStatus.Completed, 5)]
    [InlineData(BookingStatus.NoShow, 6)]
    public async Task NonBlockingBookingStatuses_DoNotBlockTheSlot(
        BookingStatus nonBlockingStatus,
        int dayOffset)
    {
        var start = Slot(dayOffset, 9);
        await SaveBookingAsync(TestData.CreateBooking(_graph, start, nonBlockingStatus));

        await SaveBookingAsync(TestData.CreateBooking(_graph, start));
    }

    [Fact]
    public async Task Booking_RejectsNonPositiveDuration()
    {
        var start = Slot(7, 9);
        var booking = TestData.CreateBooking(_graph, start);
        booking.EndDateTimeUtc = booking.StartDateTimeUtc;

        var exception = await SaveBookingExpectingFailureAsync(booking);

        AssertCheckViolation(exception, "ck_bookings_time_range");
    }

    [Fact]
    public async Task Booking_RejectsNegativePrice()
    {
        var booking = TestData.CreateBooking(_graph, Slot(8, 9));
        booking.PriceAtBooking = -0.01m;

        var exception = await SaveBookingExpectingFailureAsync(booking);

        AssertCheckViolation(exception, "ck_bookings_price_non_negative");
    }

    [Fact]
    public async Task Booking_RejectsNonPositiveDoctorCapacityUnit()
    {
        var booking = TestData.CreateBooking(_graph, Slot(9, 9));
        await SaveBookingAsync(booking);

        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """UPDATE "Bookings" SET "DoctorCapacityUnit" = 0 WHERE "Id" = @id""",
            connection);
        command.Parameters.AddWithValue("id", booking.Id);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());

        AssertCheckViolation(exception, "ck_bookings_doctor_capacity_unit_positive");
    }

    [Fact]
    public async Task Booking_RejectsUnknownStatus()
    {
        var start = Slot(20, 9);
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO "Bookings"
                ("Id", "CustomerId", "DoctorId", "ServiceId", "StartDateTimeUtc", "EndDateTimeUtc",
                 "Status", "PriceAtBooking", "DoctorCapacityUnit", "PendingExpiresAtUtc")
            VALUES
                (@id, @customerId, @doctorId, @serviceId, @start, @end,
                 @status, 500, 1, @pendingExpires)
            """,
            connection);
        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("customerId", _graph.CustomerId);
        command.Parameters.AddWithValue("doctorId", _graph.DoctorId);
        command.Parameters.AddWithValue("serviceId", _graph.ServiceId);
        command.Parameters.AddWithValue("start", start);
        command.Parameters.AddWithValue("end", start.AddMinutes(30));
        command.Parameters.AddWithValue("status", "Scheduled");
        command.Parameters.AddWithValue("pendingExpires", start.AddHours(-2));

        var exception = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());

        AssertCheckViolation(exception, "ck_bookings_status_valid");
    }

    [Fact]
    public async Task Booking_RejectsUnknownCancellationReason()
    {
        var booking = TestData.CreateBooking(_graph, Slot(10, 9), BookingStatus.Confirmed);
        booking.Status = BookingStatus.Cancelled;
        booking.CancellationReason = (CancellationReason)999;
        booking.CancelledAtUtc = DateTime.UtcNow;

        var exception = await SaveBookingExpectingFailureAsync(booking);

        AssertCheckViolation(exception, "ck_bookings_cancellation_reason_valid");
    }

    [Fact]
    public async Task Booking_RequiresConsistentCancellationFields()
    {
        var cancelledWithoutReason = TestData.CreateBooking(_graph, Slot(11, 9), BookingStatus.Confirmed);
        cancelledWithoutReason.Status = BookingStatus.Cancelled;

        var exception = await SaveBookingExpectingFailureAsync(cancelledWithoutReason);
        AssertCheckViolation(exception, "ck_bookings_cancellation_consistent");

        var confirmedWithReason = TestData.CreateBooking(_graph, Slot(11, 10), BookingStatus.Confirmed);
        confirmedWithReason.CancellationReason = CancellationReason.PatientRequest;
        confirmedWithReason.CancelledAtUtc = DateTime.UtcNow;

        var secondException = await SaveBookingExpectingFailureAsync(confirmedWithReason);
        AssertCheckViolation(secondException, "ck_bookings_cancellation_consistent");
    }

    [Fact]
    public async Task Booking_RequiresPendingExpiryNoLaterThanStart()
    {
        var missingExpiry = TestData.CreateBooking(_graph, Slot(12, 9));
        missingExpiry.PendingExpiresAtUtc = null;

        var exception = await SaveBookingExpectingFailureAsync(missingExpiry);
        AssertCheckViolation(exception, "ck_bookings_pending_expiry");

        var lateExpiry = TestData.CreateBooking(_graph, Slot(12, 10));
        lateExpiry.PendingExpiresAtUtc = lateExpiry.StartDateTimeUtc.AddMinutes(1);

        var secondException = await SaveBookingExpectingFailureAsync(lateExpiry);
        AssertCheckViolation(secondException, "ck_bookings_pending_expiry");
    }

    [Fact]
    public async Task BookingResource_RejectsInvalidTimeRangeAndCapacityUnit()
    {
        var start = Slot(13, 9);
        var booking = TestData.CreateBooking(_graph, start);
        await SaveBookingAsync(booking);

        await using (var db = CreateContext())
        {
            db.BookingResources.Add(new BookingResource
            {
                BookingId = booking.Id,
                ResourceId = _graph.ResourceId,
                CapacityUnit = 1,
                StartDateTimeUtc = start,
                EndDateTimeUtc = start,
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertCheckViolation(Assert.IsType<PostgresException>(exception.InnerException), "ck_booking_resources_time_range");
        }

        await using (var db = CreateContext())
        {
            db.BookingResources.Add(new BookingResource
            {
                BookingId = booking.Id,
                ResourceId = _graph.ResourceId,
                CapacityUnit = 0,
                StartDateTimeUtc = start,
                EndDateTimeUtc = start.AddMinutes(30),
            });

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
            AssertCheckViolation(
                Assert.IsType<PostgresException>(exception.InnerException),
                "ck_booking_resources_capacity_unit_positive");
        }
    }

    [Fact]
    public async Task ResourceReservations_BlockSameResourceAndCapacityUnit()
    {
        var start = Slot(16, 9);
        var firstBooking = TestData.CreateBooking(_graph, start);
        await SaveBookingAsync(firstBooking);
        await SaveBookingResourceAsync(firstBooking, start);

        var secondBooking = TestData.CreateBooking(
            _graph,
            start,
            customerId: _graph.SecondCustomerId,
            doctorId: _graph.SecondDoctorId);
        await SaveBookingAsync(secondBooking);

        await using var db = CreateContext();
        db.BookingResources.Add(new BookingResource
        {
            BookingId = secondBooking.Id,
            ResourceId = _graph.ResourceId,
            CapacityUnit = 1,
            StartDateTimeUtc = start,
            EndDateTimeUtc = start.AddMinutes(30),
        });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        AssertPostgresError(
            Assert.IsType<PostgresException>(exception.InnerException),
            PostgresErrorCodes.ExclusionViolation,
            "ex_booking_resources_resource_capacity");
    }

    [Fact]
    public async Task ResourceReservations_AllowDifferentCapacityUnits()
    {
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, resourceCapacity: 2);
        var start = Slot(17, 9);

        var firstBooking = TestData.CreateBooking(graph, start);
        await SaveBookingAsync(firstBooking);
        await SaveBookingResourceAsync(firstBooking, start, capacityUnit: 1, resourceId: graph.ResourceId);

        var secondBooking = TestData.CreateBooking(
            graph,
            start,
            customerId: graph.SecondCustomerId,
            doctorId: graph.SecondDoctorId);
        await SaveBookingAsync(secondBooking);
        await SaveBookingResourceAsync(secondBooking, start, capacityUnit: 2, resourceId: graph.ResourceId);
    }

    [Fact]
    public async Task ResourceReservations_AllowBackToBackReservations()
    {
        var start = Slot(18, 9);
        var firstBooking = TestData.CreateBooking(_graph, start);
        await SaveBookingAsync(firstBooking);
        await SaveBookingResourceAsync(firstBooking, start);

        var secondStart = start.AddMinutes(30);
        var secondBooking = TestData.CreateBooking(
            _graph,
            secondStart,
            customerId: _graph.SecondCustomerId,
            doctorId: _graph.SecondDoctorId);
        await SaveBookingAsync(secondBooking);
        await SaveBookingResourceAsync(secondBooking, secondStart);
    }

    private static DateTime Slot(int dayOffset, int hour, int minute = 0) =>
        new DateTime(2030, 1, 15, 0, 0, 0, DateTimeKind.Utc)
            .AddDays(dayOffset)
            .AddHours(hour)
            .AddMinutes(minute);

    private async Task SaveBookingAsync(Booking booking)
    {
        await using var db = CreateContext();
        db.Bookings.Add(booking);
        await db.SaveChangesAsync();
    }

    private async Task<PostgresException> SaveBookingExpectingFailureAsync(Booking booking)
    {
        await using var db = CreateContext();
        db.Bookings.Add(booking);

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        return Assert.IsType<PostgresException>(exception.InnerException);
    }

    private async Task SaveBookingResourceAsync(
        Booking booking,
        DateTime start,
        int capacityUnit = 1,
        Guid? resourceId = null)
    {
        await using var db = CreateContext();
        db.BookingResources.Add(new BookingResource
        {
            BookingId = booking.Id,
            ResourceId = resourceId ?? _graph.ResourceId,
            CapacityUnit = capacityUnit,
            StartDateTimeUtc = start,
            EndDateTimeUtc = start.AddMinutes(30),
        });
        await db.SaveChangesAsync();
    }

    private static void AssertPostgresError(PostgresException exception, string sqlState, string constraintName)
    {
        Assert.Equal(sqlState, exception.SqlState);
        Assert.Equal(constraintName, exception.ConstraintName);
    }

    private static void AssertCheckViolation(PostgresException exception, string constraintName) =>
        AssertPostgresError(exception, PostgresErrorCodes.CheckViolation, constraintName);
}
