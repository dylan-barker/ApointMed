using System.Net;
using System.Net.Http.Json;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Bookings;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AppointMed.Tests.Integration;

public class Phase6BookingTests : Phase6BookingTestBase
{
    public Phase6BookingTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task BookingLifecycle_CreateRescheduleConfirmCancel_EnforcesOwnershipAndReleasesResources()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var monday = FindFutureMonday();
        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "12:00:00");
        var customerUserIds = await db.Customers
            .Where(customer => customer.Id == graph.CustomerId || customer.Id == graph.SecondCustomerId)
            .ToDictionaryAsync(customer => customer.Id, customer => customer.UserId);
        var doctorUserId = await db.Doctors
            .Where(doctor => doctor.Id == graph.DoctorId)
            .Select(doctor => doctor.UserId)
            .SingleAsync();

        using var patientClient = CreateClientWithToken(
            context.Factory,
            CreateAccessToken(
                customerUserIds[graph.CustomerId],
                "Patient",
                Permissions.BookingsCreate,
                Permissions.BookingsReadOwn,
                Permissions.BookingsCancelOwn,
                Permissions.BookingsRescheduleOwn));
        using var otherPatientClient = CreateClientWithToken(
            context.Factory,
            CreateAccessToken(
                customerUserIds[graph.SecondCustomerId],
                "Patient",
                Permissions.BookingsReadOwn,
                Permissions.BookingsCancelOwn));
        using var doctorClient = CreateClientWithToken(
            context.Factory,
            CreateAccessToken(
                doctorUserId,
                "Doctor",
                Permissions.BookingsReadAssigned,
                Permissions.BookingsManageAssigned));

        var startUtc = LocalToUtc(monday, 8);
        var idempotencyKey = NewIdempotencyKey();
        var createResponse = await CreateBookingAsync(
            patientClient,
            graph.DoctorId,
            graph.ServiceId,
            startUtc,
            customerId: null,
            idempotencyKey);
        var createBody = await ReadJsonAsync(createResponse);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var bookingId = Guid.Parse(createBody["id"]!.GetValue<string>());
        Assert.Equal("Pending", createBody["status"]!.GetValue<string>());
        Assert.NotNull(createBody["pendingExpiresAtUtc"]);
        Assert.Single(createBody["resources"]!.AsArray());

        var replayResponse = await CreateBookingAsync(
            patientClient,
            graph.DoctorId,
            graph.ServiceId,
            startUtc,
            customerId: null,
            idempotencyKey);
        var replayBody = await ReadJsonAsync(replayResponse);
        Assert.Equal(HttpStatusCode.Created, replayResponse.StatusCode);
        Assert.Equal(bookingId, Guid.Parse(replayBody["id"]!.GetValue<string>()));

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await otherPatientClient.GetAsync($"/api/bookings/{bookingId}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await otherPatientClient.PostAsync($"/api/bookings/{bookingId}/cancel", content: null)).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.PostAsync($"/api/bookings/{bookingId}/confirm", content: null)).StatusCode);

        var confirmResponse = await doctorClient.PostAsync(
            $"/api/bookings/{bookingId}/confirm",
            content: null);
        var confirmBody = await ReadJsonAsync(confirmResponse);
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        Assert.Equal("Confirmed", confirmBody["status"]!.GetValue<string>());
        Assert.Null(confirmBody["pendingExpiresAtUtc"]);

        var completeEarly = await doctorClient.PostAsync(
            $"/api/bookings/{bookingId}/complete",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, completeEarly.StatusCode);
        Assert.Equal("appointment_not_started", await ReadProblemCodeAsync(completeEarly));

        var rescheduleStartUtc = LocalToUtc(monday, 9);
        using var rescheduleRequest = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/bookings/{bookingId}")
        {
            Content = JsonContent.Create(new { startDateTimeUtc = rescheduleStartUtc }),
        };
        var rescheduleResponse = await patientClient.SendAsync(rescheduleRequest);
        var rescheduleBody = await ReadJsonAsync(rescheduleResponse);
        Assert.Equal(HttpStatusCode.OK, rescheduleResponse.StatusCode);
        Assert.Equal("Pending", rescheduleBody["status"]!.GetValue<string>());
        Assert.Equal(
            rescheduleStartUtc,
            rescheduleBody["startDateTimeUtc"]!.GetValue<DateTime>().ToUniversalTime());
        Assert.Single(rescheduleBody["resources"]!.AsArray());

        var cancelResponse = await patientClient.PostAsync(
            $"/api/bookings/{bookingId}/cancel",
            content: null);
        var cancelBody = await ReadJsonAsync(cancelResponse);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        Assert.Equal("Cancelled", cancelBody["status"]!.GetValue<string>());
        Assert.Equal("PatientRequest", cancelBody["cancellationReason"]!.GetValue<string>());
        Assert.Null(cancelBody["pendingExpiresAtUtc"]);
        Assert.Empty(cancelBody["resources"]!.AsArray());

        await using var verificationDb = CreateContext();
        Assert.Equal(
            0,
            await verificationDb.BookingResources.CountAsync(
                resource => resource.BookingId == bookingId));
        Assert.Equal(
            HttpStatusCode.OK,
            (await patientClient.GetAsync($"/api/bookings/{bookingId}")).StatusCode);

        var history = await ReadJsonAsync(await patientClient.GetAsync("/api/bookings/history"));
        Assert.Equal(1, history["totalCount"]!.GetValue<int>());
        var upcoming = await ReadJsonAsync(await patientClient.GetAsync("/api/bookings/upcoming"));
        Assert.Equal(0, upcoming["totalCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task BookingActions_EnforceTimingTransitionsAndCancellationCutoff()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var nowUtc = DateTime.UtcNow;
        var futureConfirmed = TestData.CreateBooking(
            graph,
            nowUtc.AddDays(1),
            BookingStatus.Confirmed);
        var pastConfirmed = TestData.CreateBooking(
            graph,
            nowUtc.AddHours(-2),
            BookingStatus.Confirmed);
        var pastNoShow = TestData.CreateBooking(
            graph,
            nowUtc.AddHours(-4),
            BookingStatus.Confirmed,
            customerId: graph.SecondCustomerId);
        var nearPending = TestData.CreateBooking(
            graph,
            nowUtc.AddHours(3),
            BookingStatus.Pending,
            customerId: graph.SecondCustomerId);
        nearPending.PendingExpiresAtUtc = nowUtc.AddHours(2);
        var expiredPending = TestData.CreateBooking(
            graph,
            nowUtc.AddHours(5),
            BookingStatus.Pending,
            customerId: graph.SecondCustomerId);
        expiredPending.PendingExpiresAtUtc = nowUtc.AddMinutes(-5);
        db.Bookings.AddRange(
            futureConfirmed,
            pastConfirmed,
            pastNoShow,
            nearPending,
            expiredPending);
        await db.SaveChangesAsync();

        var secondCustomerUserId = await db.Customers
            .Where(customer => customer.Id == graph.SecondCustomerId)
            .Select(customer => customer.UserId)
            .SingleAsync();
        using var patientClient = CreateClientWithToken(
            context.Factory,
            CreateAccessToken(
                secondCustomerUserId,
                "Patient",
                Permissions.BookingsReadOwn,
                Permissions.BookingsCancelOwn));

        var completeFuture = await admin.PostAsync(
            $"/api/bookings/{futureConfirmed.Id}/complete",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, completeFuture.StatusCode);
        Assert.Equal("appointment_not_started", await ReadProblemCodeAsync(completeFuture));

        var confirmConfirmed = await admin.PostAsync(
            $"/api/bookings/{futureConfirmed.Id}/confirm",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, confirmConfirmed.StatusCode);
        Assert.Equal("invalid_booking_transition", await ReadProblemCodeAsync(confirmConfirmed));

        var completePast = await admin.PostAsync(
            $"/api/bookings/{pastConfirmed.Id}/complete",
            content: null);
        Assert.Equal(HttpStatusCode.OK, completePast.StatusCode);
        Assert.Equal(
            "Completed",
            (await ReadJsonAsync(completePast))["status"]!.GetValue<string>());
        var completeAgain = await admin.PostAsync(
            $"/api/bookings/{pastConfirmed.Id}/complete",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, completeAgain.StatusCode);

        var noShow = await admin.PostAsync(
            $"/api/bookings/{pastNoShow.Id}/no-show",
            content: null);
        Assert.Equal(HttpStatusCode.OK, noShow.StatusCode);
        Assert.Equal(
            "NoShow",
            (await ReadJsonAsync(noShow))["status"]!.GetValue<string>());

        var cancelNearStart = await patientClient.PostAsync(
            $"/api/bookings/{nearPending.Id}/cancel",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, cancelNearStart.StatusCode);
        Assert.Equal("cancellation_cutoff_passed", await ReadProblemCodeAsync(cancelNearStart));

        var confirmExpired = await admin.PostAsync(
            $"/api/bookings/{expiredPending.Id}/confirm",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, confirmExpired.StatusCode);
        Assert.Equal("booking_expired", await ReadProblemCodeAsync(confirmExpired));
    }

    [Fact]
    public async Task BookingQueries_ApplyFiltersPaginationAndRoleScopes()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var futureOne = TestData.CreateBooking(
            graph,
            new DateTime(2030, 1, 15, 9, 0, 0, DateTimeKind.Utc),
            BookingStatus.Pending);
        var pastOne = TestData.CreateBooking(
            graph,
            new DateTime(2020, 1, 15, 9, 0, 0, DateTimeKind.Utc),
            BookingStatus.Confirmed);
        var futureTwo = TestData.CreateBooking(
            graph,
            new DateTime(2030, 1, 16, 9, 0, 0, DateTimeKind.Utc),
            BookingStatus.Confirmed,
            customerId: graph.SecondCustomerId);
        var pastTwo = TestData.CreateBooking(
            graph,
            new DateTime(2020, 1, 16, 9, 0, 0, DateTimeKind.Utc),
            BookingStatus.Cancelled,
            customerId: graph.SecondCustomerId);
        var futureThree = TestData.CreateBooking(
            graph,
            new DateTime(2030, 1, 17, 9, 0, 0, DateTimeKind.Utc),
            BookingStatus.Confirmed,
            customerId: graph.SecondCustomerId,
            doctorId: graph.SecondDoctorId);
        db.Bookings.AddRange(futureOne, pastOne, futureTwo, pastTwo, futureThree);
        await db.SaveChangesAsync();

        var customerOneUserId = await db.Customers
            .Where(customer => customer.Id == graph.CustomerId)
            .Select(customer => customer.UserId)
            .SingleAsync();
        var doctorUserId = await db.Doctors
            .Where(doctor => doctor.Id == graph.DoctorId)
            .Select(doctor => doctor.UserId)
            .SingleAsync();
        using var patientClient = CreateClientWithToken(
            context.Factory,
            CreateAccessToken(
                customerOneUserId,
                "Patient",
                Permissions.BookingsReadOwn));
        using var doctorClient = CreateClientWithToken(
            context.Factory,
            CreateAccessToken(
                doctorUserId,
                "Doctor",
                Permissions.BookingsReadAssigned));

        var adminConfirmed = await ReadJsonAsync(
            await admin.GetAsync("/api/bookings?status=Confirmed"));
        Assert.Equal(3, adminConfirmed["totalCount"]!.GetValue<int>());
        var adminDoctorPage = await ReadJsonAsync(
            await admin.GetAsync($"/api/bookings?doctorId={graph.DoctorId}&page=1&pageSize=2"));
        Assert.Equal(4, adminDoctorPage["totalCount"]!.GetValue<int>());
        Assert.Equal(2, adminDoctorPage["items"]!.AsArray().Count);
        Assert.Equal(2, adminDoctorPage["totalPages"]!.GetValue<int>());
        var adminHistory = await ReadJsonAsync(await admin.GetAsync("/api/bookings/history"));
        Assert.Equal(5, adminHistory["totalCount"]!.GetValue<int>());
        var adminUpcoming = await ReadJsonAsync(await admin.GetAsync("/api/bookings/upcoming"));
        Assert.Equal(3, adminUpcoming["totalCount"]!.GetValue<int>());
        var adminScopedUpcoming = await ReadJsonAsync(
            await admin.GetAsync("/api/bookings?scope=Upcoming"));
        Assert.Equal(3, adminScopedUpcoming["totalCount"]!.GetValue<int>());
        var adminPast = await ReadJsonAsync(await admin.GetAsync("/api/bookings/past"));
        Assert.Equal(2, adminPast["totalCount"]!.GetValue<int>());
        var adminDate = await ReadJsonAsync(
            await admin.GetAsync("/api/bookings?from=2030-01-16&to=2030-01-16"));
        Assert.Equal(1, adminDate["totalCount"]!.GetValue<int>());

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.GetAsync($"/api/bookings?customerId={graph.SecondCustomerId}")).StatusCode);
        var patientAll = await ReadJsonAsync(await patientClient.GetAsync("/api/bookings"));
        Assert.Equal(2, patientAll["totalCount"]!.GetValue<int>());
        var patientUpcoming = await ReadJsonAsync(await patientClient.GetAsync("/api/bookings/upcoming"));
        Assert.Equal(1, patientUpcoming["totalCount"]!.GetValue<int>());
        var patientPast = await ReadJsonAsync(await patientClient.GetAsync("/api/bookings/past"));
        Assert.Equal(1, patientPast["totalCount"]!.GetValue<int>());
        var patientHistory = await ReadJsonAsync(await patientClient.GetAsync("/api/bookings/history"));
        Assert.Equal(2, patientHistory["totalCount"]!.GetValue<int>());

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await doctorClient.GetAsync($"/api/bookings?doctorId={graph.SecondDoctorId}")).StatusCode);
        var doctorAll = await ReadJsonAsync(await doctorClient.GetAsync("/api/bookings"));
        Assert.Equal(4, doctorAll["totalCount"]!.GetValue<int>());
        var doctorUpcoming = await ReadJsonAsync(await doctorClient.GetAsync("/api/bookings/upcoming"));
        Assert.Equal(2, doctorUpcoming["totalCount"]!.GetValue<int>());
    }

    [Fact]
    public async Task ExpiredPendingBookings_AreCancelledAndResourcesReleased()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var nowUtc = DateTime.UtcNow;
        var expiredStart = nowUtc.AddDays(2);
        var expiredPending = TestData.CreateBooking(graph, expiredStart, BookingStatus.Pending);
        expiredPending.PendingExpiresAtUtc = nowUtc.AddMinutes(-5);
        var livePending = TestData.CreateBooking(
            graph,
            expiredStart.AddHours(1),
            BookingStatus.Pending,
            customerId: graph.SecondCustomerId);
        db.Bookings.AddRange(expiredPending, livePending);
        db.BookingResources.Add(new BookingResource
        {
            BookingId = expiredPending.Id,
            ResourceId = graph.ResourceId,
            CapacityUnit = 1,
            StartDateTimeUtc = expiredStart,
            EndDateTimeUtc = expiredStart.AddMinutes(30),
        });
        await db.SaveChangesAsync();

        await using var scope = context.Factory.Services.CreateAsyncScope();
        var expiryService = scope.ServiceProvider.GetRequiredService<IBookingExpiryService>();
        Assert.Equal(1, await expiryService.ExpirePendingAsync(CancellationToken.None));

        await using var verificationDb = CreateContext();
        var expired = await verificationDb.Bookings.SingleAsync(
            booking => booking.Id == expiredPending.Id);
        Assert.Equal(BookingStatus.Cancelled, expired.Status);
        Assert.Equal(CancellationReason.Expired, expired.CancellationReason);
        Assert.Null(expired.PendingExpiresAtUtc);
        Assert.False(
            await verificationDb.BookingResources.AnyAsync(
                resource => resource.BookingId == expiredPending.Id));
        var live = await verificationDb.Bookings.SingleAsync(
            booking => booking.Id == livePending.Id);
        Assert.Equal(BookingStatus.Pending, live.Status);
        _ = admin;
    }

    [Fact]
    public async Task IdempotencyKey_IsRequiredAndConflictsWithDifferentRequest()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var monday = FindFutureMonday();
        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "12:00:00");
        var startUtc = LocalToUtc(monday, 8);

        using var missingKeyRequest = new HttpRequestMessage(HttpMethod.Post, "/api/bookings")
        {
            Content = JsonContent.Create(new
            {
                customerId = graph.CustomerId,
                doctorId = graph.DoctorId,
                serviceId = graph.ServiceId,
                startDateTimeUtc = startUtc,
            }),
        };
        var missingKey = await admin.SendAsync(missingKeyRequest);
        Assert.Equal(HttpStatusCode.BadRequest, missingKey.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(missingKey));

        var idempotencyKey = NewIdempotencyKey();
        var first = await CreateBookingAsync(
            admin,
            graph.DoctorId,
            graph.ServiceId,
            startUtc,
            graph.CustomerId,
            idempotencyKey);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await CreateBookingAsync(
            admin,
            graph.DoctorId,
            graph.ServiceId,
            LocalToUtc(monday, 8, 15),
            graph.CustomerId,
            idempotencyKey);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("idempotency_key_reused", await ReadProblemCodeAsync(second));

        await using var verificationDb = CreateContext();
        Assert.Equal(1, await verificationDb.Bookings.CountAsync());
    }
}
