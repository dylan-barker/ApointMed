using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class Phase5AvailabilityTests : Phase4TestBase
{
    public Phase5AvailabilityTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task WorkingHoursHolidayAndBlockedPeriods_DriveAvailability_AndRespectPermissions()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var monday = FindFutureMonday();

        var workingHoursId = await CreateWorkingHoursAsync(
            admin,
            graph.DoctorId,
            "Monday",
            "08:00:00",
            "10:00:00");

        var listResponse = await admin.GetAsync($"/api/doctors/{graph.DoctorId}/working-hours");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = (await ReadJsonAsync(listResponse)).AsArray();
        var listedHours = Assert.Single(list);
        Assert.Equal("Monday", listedHours!["dayOfWeek"]!.GetValue<string>());
        Assert.Equal(new TimeOnly(8, 0), ParseTime(listedHours["startTime"]!));
        Assert.Equal(new TimeOnly(10, 0), ParseTime(listedHours["endTime"]!));
        Assert.True(listedHours["isActive"]!.GetValue<bool>());

        var overlappingResponse = await admin.PostAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/working-hours",
            new
            {
                dayOfWeek = "Monday",
                startTime = "09:00:00",
                endTime = "11:00:00",
            });
        Assert.Equal(HttpStatusCode.Conflict, overlappingResponse.StatusCode);
        Assert.Equal("working_hours_overlap", await ReadProblemCodeAsync(overlappingResponse));

        var invalidResponse = await admin.PostAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/working-hours",
            new
            {
                dayOfWeek = "Monday",
                startTime = "10:00:00",
                endTime = "09:00:00",
            });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidResponse));

        using var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "availability.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);

        var slotsResponse = await patientClient.GetAsync(
            $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
            $"&date={FormatDate(monday)}");
        Assert.Equal(HttpStatusCode.OK, slotsResponse.StatusCode);
        var slotsBody = await ReadJsonAsync(slotsResponse);
        Assert.Equal("Africa/Johannesburg", slotsBody["timeZoneId"]!.GetValue<string>());
        Assert.Equal(30, slotsBody["durationMinutes"]!.GetValue<int>());
        var slots = slotsBody["slots"]!.AsArray();
        Assert.Equal(7, slots.Count);
        Assert.Equal(new TimeOnly(8, 0), ParseTime(slots[0]!["localStartTime"]!));
        Assert.Equal(new TimeOnly(9, 30), ParseTime(slots[^1]!["localStartTime"]!));
        Assert.Equal(new TimeOnly(10, 0), ParseTime(slots[^1]!["localEndTime"]!));

        var datesResponse = await patientClient.GetAsync(
            $"/api/availability/dates?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
            $"&from={FormatDate(monday)}&to={FormatDate(monday)}");
        Assert.Equal(HttpStatusCode.OK, datesResponse.StatusCode);
        var datesBody = await ReadJsonAsync(datesResponse);
        var dates = datesBody["dates"]!.AsArray();
        var availableDate = Assert.Single(dates);
        Assert.Equal(FormatDate(monday), availableDate!["date"]!.GetValue<string>());
        Assert.Equal(7, availableDate["availableSlotCount"]!.GetValue<int>());

        var tooWideRange = await patientClient.GetAsync(
            $"/api/availability/dates?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
            $"&from={FormatDate(monday)}&to={FormatDate(monday.AddDays(62))}");
        Assert.Equal(HttpStatusCode.BadRequest, tooWideRange.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(tooWideRange));

        var maximumRange = await patientClient.GetAsync(
            $"/api/availability/dates?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
            $"&from={FormatDate(monday)}&to={FormatDate(monday.AddDays(61))}");
        Assert.Equal(HttpStatusCode.OK, maximumRange.StatusCode);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await anonymous.GetAsync(
                $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
                $"&date={FormatDate(monday)}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await patientClient.GetAsync(
                $"/api/availability/slots?doctorId={Guid.NewGuid()}&serviceId={graph.ServiceId}" +
                $"&date={FormatDate(monday)}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await patientClient.GetAsync(
                $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={Guid.NewGuid()}" +
                $"&date={FormatDate(monday)}")).StatusCode);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.GetAsync($"/api/doctors/{graph.DoctorId}/working-hours")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.PostAsJsonAsync(
                $"/api/doctors/{graph.DoctorId}/working-hours",
                new { dayOfWeek = "Tuesday", startTime = "08:00:00", endTime = "09:00:00" })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.PostAsJsonAsync(
                "/api/holidays",
                new { date = FormatDate(monday.AddDays(1)), name = "Patient Holiday" })).StatusCode);

        var blockStartUtc = LocalToUtc(monday, 9, 0);
        var blockEndUtc = LocalToUtc(monday, 10, 0);
        var blockedResponse = await admin.PostAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/blocked-periods",
            new
            {
                startDateTimeUtc = blockStartUtc.ToString("O", CultureInfo.InvariantCulture),
                endDateTimeUtc = blockEndUtc.ToString("O", CultureInfo.InvariantCulture),
                reason = "Training",
            });
        Assert.Equal(HttpStatusCode.Created, blockedResponse.StatusCode);
        var blockedId = Guid.Parse((await ReadJsonAsync(blockedResponse))["id"]!.GetValue<string>());

        var blockedSlots = (await ReadJsonAsync(await patientClient.GetAsync(
                $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
                $"&date={FormatDate(monday)}")))["slots"]!.AsArray();
        Assert.Equal(3, blockedSlots.Count);
        Assert.Equal(new TimeOnly(8, 30), ParseTime(blockedSlots[^1]!["localStartTime"]!));

        var blockedList = (await ReadJsonAsync(await admin.GetAsync(
                $"/api/doctors/{graph.DoctorId}/blocked-periods?isActive=true")))
            .AsArray();
        Assert.Single(blockedList);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await admin.DeleteAsync($"/api/doctors/{graph.DoctorId}/blocked-periods/{blockedId}")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.DeleteAsync(
                $"/api/doctors/{graph.DoctorId}/blocked-periods/{blockedId}")).StatusCode);

        var unblockedSlots = (await ReadJsonAsync(await patientClient.GetAsync(
                $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
                $"&date={FormatDate(monday)}")))["slots"]!.AsArray();
        Assert.Equal(7, unblockedSlots.Count);

        var holidayMonday = monday.AddDays(7);
        var holidayResponse = await admin.PostAsJsonAsync(
            "/api/holidays",
            new { date = FormatDate(holidayMonday), name = "Clinic Holiday" });
        Assert.Equal(HttpStatusCode.Created, holidayResponse.StatusCode);
        var holidayId = Guid.Parse((await ReadJsonAsync(holidayResponse))["id"]!.GetValue<string>());

        Assert.Equal(
            HttpStatusCode.Conflict,
            (await admin.PostAsJsonAsync(
                "/api/holidays",
                new { date = FormatDate(holidayMonday), name = "Duplicate Holiday" })).StatusCode);

        var holidaySlots = (await ReadJsonAsync(await patientClient.GetAsync(
                $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
                $"&date={FormatDate(holidayMonday)}")))["slots"]!.AsArray();
        Assert.Empty(holidaySlots);

        var datesWithHoliday = (await ReadJsonAsync(await patientClient.GetAsync(
                $"/api/availability/dates?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
                $"&from={FormatDate(monday)}&to={FormatDate(holidayMonday)}")))["dates"]!.AsArray();
        Assert.Single(datesWithHoliday);

        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.GetAsync("/api/holidays")).StatusCode);
        Assert.Equal(
            HttpStatusCode.OK,
            (await admin.GetAsync("/api/holidays")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"/api/holidays/{holidayId}")).StatusCode);
        var reopenedSlots = (await ReadJsonAsync(await patientClient.GetAsync(
                $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
                $"&date={FormatDate(holidayMonday)}")))["slots"]!.AsArray();
        Assert.Equal(7, reopenedSlots.Count);

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await admin.DeleteAsync(
                $"/api/doctors/{graph.DoctorId}/working-hours/{workingHoursId}")).StatusCode);
        var deactivated = Assert.Single(
            (await ReadJsonAsync(await admin.GetAsync($"/api/doctors/{graph.DoctorId}/working-hours"))).AsArray());
        Assert.False(deactivated!["isActive"]!.GetValue<bool>());
    }

    [Fact]
    public async Task ScheduleChanges_RejectWhenTheyWouldStrandBookings_AndReportAffectedAppointments()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var monday = FindFutureMonday();

        var workingHoursId = await CreateWorkingHoursAsync(
            admin,
            graph.DoctorId,
            "Monday",
            "08:00:00",
            "10:00:00");

        var confirmedBooking = TestData.CreateBooking(
            graph,
            LocalToUtc(monday, 8, 0),
            BookingStatus.Confirmed);
        var expiredPendingBooking = TestData.CreateBooking(
            graph,
            LocalToUtc(monday, 9, 0),
            BookingStatus.Pending,
            customerId: graph.SecondCustomerId);
        expiredPendingBooking.PendingExpiresAtUtc = DateTime.UtcNow.AddMinutes(-5);
        db.Bookings.AddRange(confirmedBooking, expiredPendingBooking);
        await db.SaveChangesAsync();

        var deleteWorkingHours = await admin.DeleteAsync(
            $"/api/doctors/{graph.DoctorId}/working-hours/{workingHoursId}");
        Assert.Equal(HttpStatusCode.Conflict, deleteWorkingHours.StatusCode);
        await AssertAffectedBookingAsync(deleteWorkingHours, confirmedBooking.Id, "Confirmed");

        var narrowWorkingHours = await admin.PutAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/working-hours/{workingHoursId}",
            new
            {
                dayOfWeek = "Monday",
                startTime = "08:00:00",
                endTime = "08:15:00",
                isActive = true,
            });
        Assert.Equal(HttpStatusCode.Conflict, narrowWorkingHours.StatusCode);
        await AssertAffectedBookingAsync(narrowWorkingHours, confirmedBooking.Id, "Confirmed");

        var expandWorkingHours = await admin.PutAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/working-hours/{workingHoursId}",
            new
            {
                dayOfWeek = "Monday",
                startTime = "08:00:00",
                endTime = "12:00:00",
                isActive = true,
            });
        Assert.Equal(HttpStatusCode.OK, expandWorkingHours.StatusCode);
        Assert.Equal(new TimeOnly(12, 0), ParseTime((await ReadJsonAsync(expandWorkingHours))["endTime"]!));

        var deactivateWorkingHours = await admin.PutAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/working-hours/{workingHoursId}",
            new
            {
                dayOfWeek = "Monday",
                startTime = "08:00:00",
                endTime = "12:00:00",
                isActive = false,
            });
        Assert.Equal(HttpStatusCode.Conflict, deactivateWorkingHours.StatusCode);

        var unavailableException = await admin.PostAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/schedule-exceptions",
            new
            {
                date = FormatDate(monday),
                isAvailable = false,
                reason = "Conference",
            });
        Assert.Equal(HttpStatusCode.Conflict, unavailableException.StatusCode);
        await AssertAffectedBookingAsync(unavailableException, confirmedBooking.Id, "Confirmed");

        var saturday = monday.AddDays(5);
        var sunday = monday.AddDays(6);
        var createException = await admin.PostAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/schedule-exceptions",
            new
            {
                date = FormatDate(saturday),
                isAvailable = true,
                startTime = "09:00:00",
                endTime = "10:00:00",
                reason = "Saturday clinic",
            });
        Assert.Equal(HttpStatusCode.Created, createException.StatusCode);
        var exceptionId = Guid.Parse((await ReadJsonAsync(createException))["id"]!.GetValue<string>());

        var saturdayBooking = TestData.CreateBooking(
            graph,
            LocalToUtc(saturday, 9, 0),
            BookingStatus.Confirmed,
            customerId: graph.SecondCustomerId);
        await using (var bookingDb = CreateContext())
        {
            bookingDb.Bookings.Add(saturdayBooking);
            await bookingDb.SaveChangesAsync();
        }

        var moveException = await admin.PutAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/schedule-exceptions/{exceptionId}",
            new
            {
                date = FormatDate(sunday),
                isAvailable = true,
                startTime = "09:00:00",
                endTime = "10:00:00",
                reason = "Moved clinic",
            });
        Assert.Equal(HttpStatusCode.Conflict, moveException.StatusCode);
        await AssertAffectedBookingAsync(moveException, saturdayBooking.Id, "Confirmed");

        var deleteException = await admin.DeleteAsync(
            $"/api/doctors/{graph.DoctorId}/schedule-exceptions/{exceptionId}");
        Assert.Equal(HttpStatusCode.Conflict, deleteException.StatusCode);
        await AssertAffectedBookingAsync(deleteException, saturdayBooking.Id, "Confirmed");

        await CancelBookingAsync(saturdayBooking.Id);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await admin.DeleteAsync(
                $"/api/doctors/{graph.DoctorId}/schedule-exceptions/{exceptionId}")).StatusCode);

        var blockedOverlap = await admin.PostAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/blocked-periods",
            new
            {
                startDateTimeUtc = LocalToUtc(monday, 8, 0).ToString("O", CultureInfo.InvariantCulture),
                endDateTimeUtc = LocalToUtc(monday, 8, 30).ToString("O", CultureInfo.InvariantCulture),
                reason = "Overlap",
            });
        Assert.Equal(HttpStatusCode.Conflict, blockedOverlap.StatusCode);
        await AssertAffectedBookingAsync(blockedOverlap, confirmedBooking.Id, "Confirmed");

        var createBlocked = await admin.PostAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/blocked-periods",
            new
            {
                startDateTimeUtc = LocalToUtc(monday, 9, 0).ToString("O", CultureInfo.InvariantCulture),
                endDateTimeUtc = LocalToUtc(monday, 10, 0).ToString("O", CultureInfo.InvariantCulture),
                reason = "Meeting",
            });
        Assert.Equal(HttpStatusCode.Created, createBlocked.StatusCode);
        var blockedId = Guid.Parse((await ReadJsonAsync(createBlocked))["id"]!.GetValue<string>());

        var updateBlockedOverlap = await admin.PutAsJsonAsync(
            $"/api/doctors/{graph.DoctorId}/blocked-periods/{blockedId}",
            new
            {
                startDateTimeUtc = LocalToUtc(monday, 8, 0).ToString("O", CultureInfo.InvariantCulture),
                endDateTimeUtc = LocalToUtc(monday, 8, 30).ToString("O", CultureInfo.InvariantCulture),
                reason = "Moved meeting",
                isActive = true,
            });
        Assert.Equal(HttpStatusCode.Conflict, updateBlockedOverlap.StatusCode);
        await AssertAffectedBookingAsync(updateBlockedOverlap, confirmedBooking.Id, "Confirmed");

        Assert.Equal(
            HttpStatusCode.NoContent,
            (await admin.DeleteAsync($"/api/doctors/{graph.DoctorId}/blocked-periods/{blockedId}")).StatusCode);

        var holidayOverlap = await admin.PostAsJsonAsync(
            "/api/holidays",
            new { date = FormatDate(monday), name = "Conflicting Holiday" });
        Assert.Equal(HttpStatusCode.Conflict, holidayOverlap.StatusCode);
        await AssertAffectedBookingAsync(holidayOverlap, confirmedBooking.Id, "Confirmed");

        var createHoliday = await admin.PostAsJsonAsync(
            "/api/holidays",
            new { date = FormatDate(monday.AddDays(1)), name = "Quiet Holiday" });
        Assert.Equal(HttpStatusCode.Created, createHoliday.StatusCode);
        var holidayId = Guid.Parse((await ReadJsonAsync(createHoliday))["id"]!.GetValue<string>());

        var moveHoliday = await admin.PutAsJsonAsync(
            $"/api/holidays/{holidayId}",
            new { date = FormatDate(monday), name = "Moved Holiday", isActive = true });
        Assert.Equal(HttpStatusCode.Conflict, moveHoliday.StatusCode);
        await AssertAffectedBookingAsync(moveHoliday, confirmedBooking.Id, "Confirmed");

        await CancelBookingAsync(confirmedBooking.Id);
        Assert.Equal(
            HttpStatusCode.NoContent,
            (await admin.DeleteAsync(
                $"/api/doctors/{graph.DoctorId}/working-hours/{workingHoursId}")).StatusCode);
    }

    [Fact]
    public async Task Availability_ReflectsDoctorCapacityAndSharedResourceReservations()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db, doctorCapacity: 2, resourceCapacity: 1);
        var monday = FindFutureMonday();

        await CreateWorkingHoursAsync(admin, graph.DoctorId, "Monday", "08:00:00", "10:00:00");

        var startUtc = LocalToUtc(monday, 8, 0);
        var firstBooking = TestData.CreateBooking(
            graph,
            startUtc,
            BookingStatus.Confirmed,
            doctorCapacityUnit: 1);
        var secondBooking = TestData.CreateBooking(
            graph,
            startUtc,
            BookingStatus.Confirmed,
            doctorCapacityUnit: 2,
            customerId: graph.SecondCustomerId);
        db.Bookings.AddRange(firstBooking, secondBooking);
        await db.SaveChangesAsync();

        async Task<JsonArray> GetSlotsAsync()
        {
            var response = await admin.GetAsync(
                $"/api/availability/slots?doctorId={graph.DoctorId}&serviceId={graph.ServiceId}" +
                $"&date={FormatDate(monday)}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return (await ReadJsonAsync(response))["slots"]!.AsArray();
        }

        var doctorFullSlots = await GetSlotsAsync();
        Assert.Equal(5, doctorFullSlots.Count);
        Assert.Equal(new TimeOnly(8, 30), ParseTime(doctorFullSlots[0]!["localStartTime"]!));

        var resourceBookingStart = LocalToUtc(monday, 8, 30);
        var resourceBooking = TestData.CreateBooking(
            graph,
            resourceBookingStart,
            BookingStatus.Confirmed,
            customerId: graph.CustomerId,
            doctorId: graph.SecondDoctorId);
        await using (var resourceDb = CreateContext())
        {
            resourceDb.Bookings.Add(resourceBooking);
            resourceDb.BookingResources.Add(new BookingResource
            {
                BookingId = resourceBooking.Id,
                ResourceId = graph.ResourceId,
                CapacityUnit = 1,
                StartDateTimeUtc = resourceBookingStart,
                EndDateTimeUtc = resourceBookingStart.AddMinutes(30),
            });
            await resourceDb.SaveChangesAsync();
        }

        var resourceBlockedSlots = await GetSlotsAsync();
        Assert.Equal(3, resourceBlockedSlots.Count);
        Assert.Equal(new TimeOnly(9, 0), ParseTime(resourceBlockedSlots[0]!["localStartTime"]!));
    }

    private static async Task<Guid> CreateWorkingHoursAsync(
        HttpClient admin,
        Guid doctorId,
        string dayOfWeek,
        string startTime,
        string endTime)
    {
        var response = await admin.PostAsJsonAsync(
            $"/api/doctors/{doctorId}/working-hours",
            new { dayOfWeek, startTime, endTime });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        return Guid.Parse(body["id"]!.GetValue<string>());
    }

    private static async Task AssertAffectedBookingAsync(
        HttpResponseMessage response,
        Guid bookingId,
        string expectedStatus)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("schedule_change_affects_bookings", body["code"]!.GetValue<string>());
        var affected = body["affectedBookings"]!.AsArray();
        var booking = Assert.Single(affected);
        Assert.Equal(bookingId.ToString(), booking!["id"]!.GetValue<string>());
        Assert.Equal(expectedStatus, booking["status"]!.GetValue<string>());
        Assert.NotNull(booking["doctorId"]);
        Assert.NotNull(booking["customerId"]);
        Assert.NotNull(booking["serviceId"]);
        Assert.NotNull(booking["startDateTimeUtc"]);
        Assert.NotNull(booking["endDateTimeUtc"]);
    }

    private async Task CancelBookingAsync(Guid bookingId)
    {
        await using var db = CreateContext();
        var booking = await db.Bookings.SingleAsync(candidate => candidate.Id == bookingId);
        booking.Status = BookingStatus.Cancelled;
        booking.CancellationReason = CancellationReason.PatientRequest;
        booking.CancelledAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    private static DateOnly FindFutureMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var daysUntilMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
        if (daysUntilMonday < 10)
        {
            daysUntilMonday += 7;
        }

        return today.AddDays(daysUntilMonday);
    }

    private static DateTime LocalToUtc(DateOnly date, int localHour, int localMinute) =>
        new DateTime(date.Year, date.Month, date.Day, localHour, localMinute, 0, DateTimeKind.Utc)
            .AddHours(-2);

    private static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static TimeOnly ParseTime(JsonNode value) =>
        TimeOnly.Parse(value.GetValue<string>(), CultureInfo.InvariantCulture);
}
