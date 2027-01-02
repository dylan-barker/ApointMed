using System.Net;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class BookingConcurrencyTests : Phase6BookingTestBase
{
    public BookingConcurrencyTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task ConcurrentRequests_ForSingleCapacitySlot_OnlyOneSucceeds()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, doctorCapacity: 1, resourceCapacity: 1);
        var monday = FindFutureMonday();
        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "12:00:00");
        var customers = new List<Guid> { graph.CustomerId, graph.SecondCustomerId };
        for (var index = 0; index < 4; index++)
        {
            customers.Add(await TestData.CreateCustomerAsync(db, $"booking-single-{index}"));
        }

        var startUtc = LocalToUtc(monday, 8);
        var responses = await Task.WhenAll(customers.Select(customerId =>
            CreateBookingAsync(
                admin,
                graph.DoctorId,
                graph.ServiceId,
                startUtc,
                customerId,
                NewIdempotencyKey())));
        try
        {
            Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
            Assert.Equal(
                customers.Count - 1,
                responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        await using var verificationDb = CreateContext();
        var bookings = await verificationDb.Bookings
            .Where(booking => booking.DoctorId == graph.DoctorId && booking.StartDateTimeUtc == startUtc)
            .ToListAsync();
        var booking = Assert.Single(bookings);
        Assert.Equal(
            1,
            await verificationDb.BookingResources.CountAsync(resource => resource.BookingId == booking.Id));
    }

    [Fact]
    public async Task ConcurrentRequests_ForCapacityThree_ExactlyThreeSucceed()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, doctorCapacity: 3, resourceCapacity: 3);
        var monday = FindFutureMonday();
        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "12:00:00");
        var customers = new List<Guid> { graph.CustomerId, graph.SecondCustomerId };
        for (var index = 0; index < 4; index++)
        {
            customers.Add(await TestData.CreateCustomerAsync(db, $"booking-capacity-{index}"));
        }

        var startUtc = LocalToUtc(monday, 8);
        var responses = await Task.WhenAll(customers.Select(customerId =>
            CreateBookingAsync(
                admin,
                graph.DoctorId,
                graph.ServiceId,
                startUtc,
                customerId,
                NewIdempotencyKey())));
        try
        {
            Assert.Equal(3, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
            Assert.Equal(
                customers.Count - 3,
                responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        await using var verificationDb = CreateContext();
        var bookings = await verificationDb.Bookings
            .Where(booking =>
                booking.DoctorId == graph.DoctorId &&
                booking.StartDateTimeUtc == startUtc &&
                (booking.Status == BookingStatus.Pending ||
                 booking.Status == BookingStatus.Confirmed))
            .ToListAsync();
        Assert.Equal(3, bookings.Count);
        var bookingIds = bookings.Select(booking => booking.Id).ToArray();
        Assert.Equal(
            3,
            await verificationDb.BookingResources.CountAsync(
                resource => bookingIds.Contains(resource.BookingId)));
    }

    [Fact]
    public async Task ConcurrentRequests_SharingOneRoom_AllowOnlyOneBooking()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, doctorCapacity: 2, resourceCapacity: 1);
        db.DoctorServices.Add(new DoctorService
        {
            DoctorId = graph.SecondDoctorId,
            ServiceId = graph.ServiceId,
        });
        await db.SaveChangesAsync();
        var monday = FindFutureMonday();
        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "12:00:00");
        await CreateWorkingHoursAsync(admin, graph.SecondDoctorId, "Monday", "08:00:00", "12:00:00");

        var startUtc = LocalToUtc(monday, 8);
        var responses = await Task.WhenAll(
            CreateBookingAsync(
                admin,
                graph.DoctorId,
                graph.ServiceId,
                startUtc,
                graph.CustomerId,
                NewIdempotencyKey()),
            CreateBookingAsync(
                admin,
                graph.SecondDoctorId,
                graph.ServiceId,
                startUtc,
                graph.SecondCustomerId,
                NewIdempotencyKey()));
        try
        {
            Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
            Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        await using var verificationDb = CreateContext();
        var bookings = await verificationDb.Bookings
            .Where(booking =>
                booking.ServiceId == graph.ServiceId &&
                booking.StartDateTimeUtc == startUtc)
            .ToListAsync();
        var booking = Assert.Single(bookings);
        Assert.Equal(
            1,
            await verificationDb.BookingResources.CountAsync(resource => resource.BookingId == booking.Id));
    }

    [Fact]
    public async Task ConcurrentRequests_WithOverlappingDurations_Conflict()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, doctorCapacity: 1, resourceCapacity: 2);
        var longService = new Service
        {
            Name = $"Long service {Guid.NewGuid():N}",
            DurationMinutes = 60,
            Price = 750m,
            IsActive = true,
        };
        db.Services.Add(longService);
        db.DoctorServices.Add(new DoctorService
        {
            DoctorId = graph.DoctorId,
            ServiceId = longService.Id,
        });
        await db.SaveChangesAsync();
        var monday = FindFutureMonday();
        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "12:00:00");

        var responses = await Task.WhenAll(
            CreateBookingAsync(
                admin,
                graph.DoctorId,
                longService.Id,
                LocalToUtc(monday, 8),
                graph.CustomerId,
                NewIdempotencyKey()),
            CreateBookingAsync(
                admin,
                graph.DoctorId,
                graph.ServiceId,
                LocalToUtc(monday, 8, 15),
                graph.SecondCustomerId,
                NewIdempotencyKey()));
        try
        {
            Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
            Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        await using var verificationDb = CreateContext();
        Assert.Equal(
            1,
            await verificationDb.Bookings.CountAsync(booking =>
                booking.DoctorId == graph.DoctorId &&
                booking.StartDateTimeUtc >= LocalToUtc(monday, 8) &&
                booking.StartDateTimeUtc < LocalToUtc(monday, 10)));
    }

    [Fact]
    public async Task RepeatedIdempotencyKey_ConcurrentRequests_ReplayOneBooking()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, doctorCapacity: 1, resourceCapacity: 1);
        var monday = FindFutureMonday();
        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "12:00:00");
        var startUtc = LocalToUtc(monday, 8);
        var idempotencyKey = "same-request-" + Guid.NewGuid().ToString("N");

        var responses = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ =>
            CreateBookingAsync(
                admin,
                graph.DoctorId,
                graph.ServiceId,
                startUtc,
                graph.CustomerId,
                idempotencyKey)));
        try
        {
            Assert.All(
                responses,
                response => Assert.Equal(HttpStatusCode.Created, response.StatusCode));
            var bookingIds = new List<Guid>();
            foreach (var response in responses)
            {
                bookingIds.Add(Guid.Parse((await ReadJsonAsync(response))["id"]!.GetValue<string>()));
            }

            Assert.Single(bookingIds.Distinct());
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }

        await using var verificationDb = CreateContext();
        Assert.Equal(1, await verificationDb.Bookings.CountAsync());
        Assert.Equal(1, await verificationDb.IdempotencyRecords.CountAsync());
    }
}
