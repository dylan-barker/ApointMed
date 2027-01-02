using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using Xunit;

namespace AppointMed.Tests.Integration;

public class Phase10ReportsTests : Phase4TestBase
{
    private static readonly DateOnly ReportFrom = new(2027, 3, 1);
    private static readonly DateOnly ReportTo = new(2027, 3, 8);

    public Phase10ReportsTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Administrator_ReportMatchesSeededAggregatesWithoutPatientDetails()
    {
        await using var context = await CreateAdminContextAsync();
        await using var db = CreateContext();
        var graph = await TestData.CreateGraphAsync(db);
        var localNineAmUtc = LocalToUtc(ReportFrom, 9);

        db.WorkingHours.AddRange(
            new WorkingHours
            {
                DoctorId = graph.DoctorId,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(13, 0),
                IsActive = true,
            },
            new WorkingHours
            {
                DoctorId = graph.SecondDoctorId,
                DayOfWeek = DayOfWeek.Monday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(10, 0),
                IsActive = true,
            });
        db.BlockedPeriods.Add(new BlockedPeriod
        {
            DoctorId = graph.DoctorId,
            StartDateTimeUtc = LocalToUtc(ReportFrom, 12, 30),
            EndDateTimeUtc = LocalToUtc(ReportFrom, 13),
            Reason = "Seeded block",
            IsActive = true,
        });
        db.Holidays.Add(new Holiday
        {
            Date = ReportTo,
            Name = "Seeded holiday",
            IsActive = true,
        });
        db.Bookings.AddRange(
            TestData.CreateBooking(graph, localNineAmUtc, BookingStatus.Pending),
            TestData.CreateBooking(graph, localNineAmUtc.AddHours(1), BookingStatus.Confirmed),
            TestData.CreateBooking(graph, localNineAmUtc.AddHours(1).AddMinutes(30), BookingStatus.Cancelled),
            TestData.CreateBooking(graph, localNineAmUtc.AddHours(2), BookingStatus.Completed),
            TestData.CreateBooking(graph, localNineAmUtc.AddHours(2).AddMinutes(30), BookingStatus.NoShow),
            TestData.CreateBooking(
                graph,
                localNineAmUtc,
                BookingStatus.Completed,
                doctorId: graph.SecondDoctorId),
            TestData.CreateBooking(
                graph,
                localNineAmUtc.AddDays(8),
                BookingStatus.Pending));
        await db.SaveChangesAsync();

        var response = await context.Client.GetAsync(
            $"/api/admin/reports?from={ReportFrom:yyyy-MM-dd}&to={ReportTo:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var jsonText = await response.Content.ReadAsStringAsync();
        var body = JsonNode.Parse(jsonText)!;
        Assert.Equal(ReportFrom.ToString("yyyy-MM-dd"), body["from"]!.GetValue<string>());
        Assert.Equal(ReportTo.ToString("yyyy-MM-dd"), body["to"]!.GetValue<string>());
        Assert.Equal("Africa/Johannesburg", body["timeZoneId"]!.GetValue<string>());
        Assert.Equal(6, body["totalBookings"]!.GetValue<int>());

        var statusCounts = body["bookingsByStatus"]!
            .AsArray()
            .ToDictionary(
                item => item!["status"]!.GetValue<string>(),
                item => item!["count"]!.GetValue<int>());
        Assert.Equal(1, statusCounts["Pending"]);
        Assert.Equal(1, statusCounts["Confirmed"]);
        Assert.Equal(1, statusCounts["Cancelled"]);
        Assert.Equal(2, statusCounts["Completed"]);
        Assert.Equal(1, statusCounts["NoShow"]);
        Assert.Equal(0.1667m, body["cancellationRate"]!.GetValue<decimal>());
        Assert.Equal(0.1667m, body["noShowRate"]!.GetValue<decimal>());

        var doctorRows = body["bookingsByDoctor"]!.AsArray();
        var firstDoctor = doctorRows.Single(
            row => Guid.Parse(row!["doctorId"]!.GetValue<string>()) == graph.DoctorId)!;
        Assert.Equal("Doctor One", firstDoctor["doctorName"]!.GetValue<string>());
        Assert.Equal(5, firstDoctor["totalBookings"]!.GetValue<int>());
        Assert.Equal(0.5714m, firstDoctor["utilisationRate"]!.GetValue<decimal>());
        var secondDoctor = doctorRows.Single(
            row => Guid.Parse(row!["doctorId"]!.GetValue<string>()) == graph.SecondDoctorId)!;
        Assert.Equal("Doctor Two", secondDoctor["doctorName"]!.GetValue<string>());
        Assert.Equal(1, secondDoctor["totalBookings"]!.GetValue<int>());
        Assert.Equal(0.5m, secondDoctor["utilisationRate"]!.GetValue<decimal>());
        Assert.Equal(0.5556m, body["utilisationRate"]!.GetValue<decimal>());

        var serviceRow = Assert.Single(body["bookingsByService"]!.AsArray());
        Assert.Equal(graph.ServiceId, Guid.Parse(serviceRow!["serviceId"]!.GetValue<string>()));
        Assert.Equal(6, serviceRow["totalBookings"]!.GetValue<int>());

        Assert.DoesNotContain(graph.CustomerId.ToString(), jsonText, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(graph.SecondCustomerId.ToString(), jsonText, StringComparison.OrdinalIgnoreCase);
        using var document = JsonDocument.Parse(jsonText);
        Assert.False(document.RootElement.TryGetProperty("customerId", out _));
    }

    [Fact]
    public async Task EmptyReport_ReturnsZeroTotalsAndNullRates()
    {
        await using var context = await CreateAdminContextAsync();

        var response = await context.Client.GetAsync(
            $"/api/admin/reports?from={ReportFrom:yyyy-MM-dd}&to={ReportTo:yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(0, body["totalBookings"]!.GetValue<int>());
        Assert.Empty(body["bookingsByDoctor"]!.AsArray());
        Assert.Empty(body["bookingsByService"]!.AsArray());
        Assert.All(
            body["bookingsByStatus"]!.AsArray(),
            row => Assert.Equal(0, row!["count"]!.GetValue<int>()));
        Assert.Null(body["cancellationRate"]);
        Assert.Null(body["noShowRate"]);
        Assert.Null(body["utilisationRate"]);
    }

    [Fact]
    public async Task Report_RefusesOtherRolesAndInvalidDateRanges()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "phase10.report.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);
        await CreateDoctorAsync(admin, "phase10.report.doctor@appointmed.test");
        var doctorTokens = await LoginSuccessAsync(
            anonymous,
            "phase10.report.doctor@appointmed.test");
        using var doctorClient = CreateClientWithToken(context.Factory, doctorTokens.AccessToken);
        var path = "/api/admin/reports?from=2027-03-01&to=2027-03-08";

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await patientClient.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await doctorClient.GetAsync(path)).StatusCode);

        var missingFrom = await admin.GetAsync("/api/admin/reports?to=2027-03-08");
        Assert.Equal(HttpStatusCode.BadRequest, missingFrom.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(missingFrom));

        var reversedRange = await admin.GetAsync(
            "/api/admin/reports?from=2027-03-08&to=2027-03-01");
        Assert.Equal(HttpStatusCode.BadRequest, reversedRange.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(reversedRange));

        var tooLong = await admin.GetAsync(
            "/api/admin/reports?from=2027-01-01&to=2028-01-02");
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(tooLong));
    }

    private static DateTime LocalToUtc(DateOnly date, int hour, int minute = 0) =>
        DateTime.SpecifyKind(
            new DateTime(date.Year, date.Month, date.Day, hour, minute, 0).AddHours(-2),
            DateTimeKind.Utc);
}
