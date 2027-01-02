using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class Phase9AdministrationTests : Phase4TestBase
{
    private const string SecondAdminPassword = "Second#AdminPassw0rd!";

    public Phase9AdministrationTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Administrator_CanCreateAndDeactivateAdministrators_ButNotTheLastOne()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        const string secondAdminEmail = "phase9.second.admin@appointmed.test";

        var createResponse = await admin.PostAsJsonAsync("/api/users", new
        {
            email = secondAdminEmail,
            password = SecondAdminPassword,
            firstName = "Grace",
            lastName = "Hopper",
            phoneNumber = "0825550102",
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await ReadJsonAsync(createResponse);
        var secondAdminId = Guid.Parse(created["id"]!.GetValue<string>());
        Assert.Contains("Administrator", created["roles"]!.AsArray().Select(role => role!.GetValue<string>()));

        var listResponse = await admin.GetAsync("/api/users?role=Administrator&isActive=true&pageSize=100");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await ReadJsonAsync(listResponse);
        Assert.Equal(2, list["items"]!.AsArray().Count);

        var anonymous = context.Factory.CreateClient();
        var secondAdmin = await LoginSuccessAsync(anonymous, secondAdminEmail, SecondAdminPassword);
        using var secondAdminClient = CreateClientWithToken(context.Factory, secondAdmin.AccessToken);

        var deactivateFirst = await secondAdminClient.PutAsJsonAsync($"/api/users/{context.Tokens.UserId}", new
        {
            email = AdminEmail,
            firstName = "Ada",
            lastName = "Lovelace",
            phoneNumber = (string?)null,
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, deactivateFirst.StatusCode);
        Assert.False((await ReadJsonAsync(deactivateFirst))["isActive"]!.GetValue<bool>());

        var deactivateLast = await secondAdminClient.PutAsJsonAsync($"/api/users/{secondAdminId}", new
        {
            email = secondAdminEmail,
            firstName = "Grace",
            lastName = "Hopper",
            phoneNumber = "0825550102",
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.Conflict, deactivateLast.StatusCode);
        Assert.Equal("last_administrator_required", await ReadProblemCodeAsync(deactivateLast));

        var reactivateFirst = await secondAdminClient.PutAsJsonAsync($"/api/users/{context.Tokens.UserId}", new
        {
            email = AdminEmail,
            firstName = "Ada",
            lastName = "Lovelace",
            phoneNumber = (string?)null,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, reactivateFirst.StatusCode);
        Assert.True((await ReadJsonAsync(reactivateFirst))["isActive"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Administrator_CanUpdateUsersAndRolePermissions_WithAuditTrail()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "phase9.user.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);

        var listResponse = await admin.GetAsync("/api/users?search=phase9.user.patient");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await ReadJsonAsync(listResponse);
        var listedPatient = Assert.Single(list["items"]!.AsArray());
        Assert.Contains("Patient", listedPatient!["roles"]!.AsArray().Select(role => role!.GetValue<string>()));

        var getUserResponse = await admin.GetAsync($"/api/users/{patient.UserId}");
        Assert.Equal(HttpStatusCode.OK, getUserResponse.StatusCode);

        var updateResponse = await admin.PutAsJsonAsync($"/api/users/{patient.UserId}", new
        {
            email = "phase9.user.patient2@appointmed.test",
            firstName = "Updated",
            lastName = "Patient",
            phoneNumber = "0825550199",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadJsonAsync(updateResponse);
        Assert.Equal("phase9.user.patient2@appointmed.test", updated["email"]!.GetValue<string>());
        Assert.Equal("Updated", updated["firstName"]!.GetValue<string>());

        var deactivateResponse = await admin.PutAsJsonAsync($"/api/users/{patient.UserId}", new
        {
            email = "phase9.user.patient2@appointmed.test",
            firstName = "Updated",
            lastName = "Patient",
            phoneNumber = "0825550199",
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await patientClient.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await RefreshAsync(anonymous, patient.RefreshToken)).StatusCode);

        var rolesResponse = await admin.GetAsync("/api/roles");
        Assert.Equal(HttpStatusCode.OK, rolesResponse.StatusCode);
        var roles = (await ReadJsonAsync(rolesResponse)).AsArray();
        var patientRole = roles.Single(role => role!["name"]!.GetValue<string>() == "Patient")!;
        var patientRoleId = Guid.Parse(patientRole["id"]!.GetValue<string>());
        var patientPermissions = patientRole["permissions"]!
            .AsArray()
            .Select(permission => permission!["name"]!.GetValue<string>())
            .ToList();
        patientPermissions.Add(Permissions.CustomersRead);

        var updateRoleResponse = await admin.PutAsJsonAsync(
            $"/api/roles/{patientRoleId}/permissions",
            new { permissions = patientPermissions });
        Assert.Equal(HttpStatusCode.OK, updateRoleResponse.StatusCode);
        var updatedRole = await ReadJsonAsync(updateRoleResponse);
        Assert.Contains(
            Permissions.CustomersRead,
            updatedRole["permissions"]!.AsArray().Select(permission => permission!["name"]!.GetValue<string>()));

        var permissionsResponse = await admin.GetAsync("/api/permissions");
        Assert.Equal(HttpStatusCode.OK, permissionsResponse.StatusCode);
        Assert.Contains(
            Permissions.CustomersRead,
            (await ReadJsonAsync(permissionsResponse)).AsArray().Select(permission => permission!["name"]!.GetValue<string>()));

        var adminRole = roles.Single(role => role!["name"]!.GetValue<string>() == "Administrator")!;
        var adminRoleId = Guid.Parse(adminRole["id"]!.GetValue<string>());
        var strippedAdminPermissions = adminRole["permissions"]!
            .AsArray()
            .Select(permission => permission!["name"]!.GetValue<string>())
            .Where(name => name != Permissions.UsersManage)
            .ToArray();
        var stripResponse = await admin.PutAsJsonAsync(
            $"/api/roles/{adminRoleId}/permissions",
            new { permissions = strippedAdminPermissions });
        Assert.Equal(HttpStatusCode.Conflict, stripResponse.StatusCode);
        Assert.Equal("administrator_role_requires_core_permissions", await ReadProblemCodeAsync(stripResponse));

        using var db = CreateContext();
        Assert.True(await db.AuditLogs.AnyAsync(log => log.Action == "user_updated"));
        Assert.True(await db.AuditLogs.AnyAsync(log => log.Action == "user_deactivated"));
        var roleAudit = await db.AuditLogs
            .AsNoTracking()
            .SingleAsync(log => log.Action == "role_permissions_updated");
        Assert.Contains(Permissions.CustomersRead, roleAudit.NewValues);
    }

    [Fact]
    public async Task BookingPolicy_CanBeReadAndUpdated_WithValidationAndAuditTrail()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;

        var getResponse = await admin.GetAsync("/api/booking-policy");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var policy = await ReadJsonAsync(getResponse);
        Assert.Equal("Africa/Johannesburg", policy["clinicTimeZoneId"]!.GetValue<string>());
        Assert.Equal(15, policy["slotIntervalMinutes"]!.GetValue<int>());

        var invalidTimeZone = await admin.PutAsJsonAsync("/api/booking-policy", Policy(
            clinicTimeZoneId: "Not/AZone"));
        Assert.Equal(HttpStatusCode.BadRequest, invalidTimeZone.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidTimeZone));

        var invalidRange = await admin.PutAsJsonAsync("/api/booking-policy", Policy(
            slotIntervalMinutes: 0));
        Assert.Equal(HttpStatusCode.BadRequest, invalidRange.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidRange));

        var noticeOutsideWindow = await admin.PutAsJsonAsync("/api/booking-policy", Policy(
            minimumBookingNoticeMinutes: 2000,
            bookingWindowDays: 1));
        Assert.Equal(HttpStatusCode.BadRequest, noticeOutsideWindow.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(noticeOutsideWindow));

        var updateResponse = await admin.PutAsJsonAsync("/api/booking-policy", Policy(
            clinicTimeZoneId: "UTC",
            pendingHoldHours: 12,
            pendingExpiryBeforeAppointmentMinutes: 60,
            patientCancellationCutoffHours: 48,
            minimumBookingNoticeMinutes: 30,
            bookingWindowDays: 30,
            slotIntervalMinutes: 30));
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await ReadJsonAsync(updateResponse);
        Assert.Equal("UTC", updated["clinicTimeZoneId"]!.GetValue<string>());
        Assert.Equal(30, updated["slotIntervalMinutes"]!.GetValue<int>());

        var reread = await ReadJsonAsync(await admin.GetAsync("/api/booking-policy"));
        Assert.Equal(30, reread["slotIntervalMinutes"]!.GetValue<int>());

        using var db = CreateContext();
        var audit = await db.AuditLogs
            .AsNoTracking()
            .SingleAsync(log => log.Action == "booking_policy_updated");
        using var oldValues = JsonDocument.Parse(audit.OldValues!);
        using var newValues = JsonDocument.Parse(audit.NewValues!);
        Assert.Equal(15, oldValues.RootElement.GetProperty("slotIntervalMinutes").GetInt32());
        Assert.Equal(30, newValues.RootElement.GetProperty("slotIntervalMinutes").GetInt32());
    }

    [Fact]
    public async Task EveryAdministrativeAction_IsRefusedToPatientsAndDoctors()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var doctorId = await CreateDoctorAsync(admin, "phase9.doctor@appointmed.test");
        var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "phase9.forbidden.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);
        var doctorTokens = await LoginSuccessAsync(anonymous, "phase9.doctor@appointmed.test");
        using var doctorClient = CreateClientWithToken(context.Factory, doctorTokens.AccessToken);

        var id = Guid.NewGuid();
        var requests = new (HttpMethod Method, string Path)[]
        {
            (HttpMethod.Get, "/api/users"),
            (HttpMethod.Get, $"/api/users/{id}"),
            (HttpMethod.Post, "/api/users"),
            (HttpMethod.Put, $"/api/users/{id}"),
            (HttpMethod.Get, "/api/roles"),
            (HttpMethod.Put, $"/api/roles/{id}/permissions"),
            (HttpMethod.Get, "/api/permissions"),
            (HttpMethod.Get, "/api/booking-policy"),
            (HttpMethod.Put, "/api/booking-policy"),
            (HttpMethod.Post, "/api/doctors"),
            (HttpMethod.Put, $"/api/doctors/{doctorId}"),
            (HttpMethod.Post, "/api/specialties"),
            (HttpMethod.Put, $"/api/specialties/{id}"),
            (HttpMethod.Post, "/api/services"),
            (HttpMethod.Put, $"/api/services/{id}"),
            (HttpMethod.Delete, $"/api/services/{id}"),
            (HttpMethod.Post, "/api/resource-types"),
            (HttpMethod.Put, $"/api/resource-types/{id}"),
            (HttpMethod.Post, "/api/resources"),
            (HttpMethod.Put, $"/api/resources/{id}"),
            (HttpMethod.Get, "/api/holidays"),
            (HttpMethod.Post, "/api/holidays"),
            (HttpMethod.Put, $"/api/holidays/{id}"),
            (HttpMethod.Delete, $"/api/holidays/{id}"),
            (HttpMethod.Get, $"/api/doctors/{doctorId}/working-hours"),
            (HttpMethod.Post, $"/api/doctors/{doctorId}/working-hours"),
            (HttpMethod.Put, $"/api/doctors/{doctorId}/working-hours/{id}"),
            (HttpMethod.Delete, $"/api/doctors/{doctorId}/working-hours/{id}"),
            (HttpMethod.Get, $"/api/doctors/{doctorId}/blocked-periods"),
            (HttpMethod.Post, $"/api/doctors/{doctorId}/blocked-periods"),
            (HttpMethod.Put, $"/api/doctors/{doctorId}/blocked-periods/{id}"),
            (HttpMethod.Delete, $"/api/doctors/{doctorId}/blocked-periods/{id}"),
            (HttpMethod.Get, $"/api/doctors/{doctorId}/schedule-exceptions"),
            (HttpMethod.Post, $"/api/doctors/{doctorId}/schedule-exceptions"),
            (HttpMethod.Put, $"/api/doctors/{doctorId}/schedule-exceptions/{id}"),
            (HttpMethod.Delete, $"/api/doctors/{doctorId}/schedule-exceptions/{id}"),
        };

        foreach (var (method, path) in requests)
        {
            foreach (var (role, client) in new[] { ("Patient", patientClient), ("Doctor", doctorClient) })
            {
                using var request = new HttpRequestMessage(method, path);
                if (method != HttpMethod.Get)
                {
                    request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
                }

                var response = await client.SendAsync(request);
                Assert.True(
                    response.StatusCode == HttpStatusCode.Forbidden,
                    $"{role} {method} {path} returned {(int)response.StatusCode}.");
            }
        }
    }

    private static object Policy(
        string clinicTimeZoneId = "Africa/Johannesburg",
        int pendingHoldHours = 24,
        int pendingExpiryBeforeAppointmentMinutes = 120,
        int patientCancellationCutoffHours = 24,
        int minimumBookingNoticeMinutes = 120,
        int bookingWindowDays = 60,
        int slotIntervalMinutes = 15) =>
        new
        {
            clinicTimeZoneId,
            pendingHoldHours,
            pendingExpiryBeforeAppointmentMinutes,
            patientCancellationCutoffHours,
            minimumBookingNoticeMinutes,
            bookingWindowDays,
            slotIntervalMinutes,
        };
}
