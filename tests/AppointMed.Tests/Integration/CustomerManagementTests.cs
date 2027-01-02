using System.Net;
using System.Net.Http.Json;
using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class CustomerManagementTests : Phase4TestBase
{
    public CustomerManagementTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task CreateCustomer_ReturnsAdminFields_AndRejectsDuplicatesAndInvalidInput()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;

        var createResponse = await admin.PostAsJsonAsync("/api/customers", new
        {
            email = "created.patient@appointmed.test",
            firstName = "Created",
            lastName = "Patient",
            phoneNumber = "+27123456789",
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var body = await ReadJsonAsync(createResponse);
        var customerId = Guid.Parse(body["id"]!.GetValue<string>());
        Assert.Equal("created.patient@appointmed.test", body["email"]!.GetValue<string>());
        Assert.Equal("Created", body["firstName"]!.GetValue<string>());
        Assert.Equal("Patient", body["lastName"]!.GetValue<string>());
        Assert.Equal("+27123456789", body["phoneNumber"]!.GetValue<string>());
        Assert.NotNull(body["userId"]);
        Assert.True(body["isActive"]!.GetValue<bool>());
        Assert.NotNull(body["createdAtUtc"]);
        Assert.NotNull(body["updatedAtUtc"]);
        Assert.Equal($"/api/customers/{customerId}", createResponse.Headers.Location?.OriginalString);

        var duplicateResponse = await admin.PostAsJsonAsync("/api/customers", new
        {
            email = "CREATED.PATIENT@appointmed.test",
            firstName = "Other",
            lastName = "Patient",
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal("email_already_registered", await ReadProblemCodeAsync(duplicateResponse));

        var invalidResponse = await admin.PostAsJsonAsync("/api/customers", new
        {
            email = "not-an-email",
            firstName = "",
            lastName = "",
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidResponse));

        await using var db = CreateContext();
        Assert.Equal(1, await db.Customers.CountAsync(customer => customer.Id == customerId));
    }

    [Fact]
    public async Task CustomerAccess_ReturnsOnlyRoleAppropriateFields_AndEnforcesOwnership()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();

        var patientA = await RegisterSuccessAsync(anonymous, "patient.a@appointmed.test");
        var patientAProfile = await GetMyProfileAsync(context.Factory, patientA);
        var patientB = await RegisterSuccessAsync(anonymous, "patient.b@appointmed.test");
        var patientBProfile = await GetMyProfileAsync(context.Factory, patientB);

        using var patientAClient = CreateClientWithToken(context.Factory, patientA.AccessToken);
        using var patientBClient = CreateClientWithToken(context.Factory, patientB.AccessToken);

        var ownResponse = await patientAClient.GetAsync($"/api/customers/{patientAProfile}");
        Assert.Equal(HttpStatusCode.OK, ownResponse.StatusCode);
        var ownBody = await ReadJsonAsync(ownResponse);
        Assert.Equal(patientAProfile, Guid.Parse(ownBody["id"]!.GetValue<string>()));
        Assert.Equal(patientA.Email, ownBody["email"]!.GetValue<string>());
        Assert.Null(ownBody["userId"]);
        Assert.Null(ownBody["isActive"]);
        Assert.Null(ownBody["createdAtUtc"]);
        Assert.Null(ownBody["updatedAtUtc"]);
        Assert.Null(ownBody["privacyConsentAtUtc"]);

        var otherResponse = await patientAClient.GetAsync($"/api/customers/{patientBProfile}");
        Assert.Equal(HttpStatusCode.Forbidden, otherResponse.StatusCode);
        Assert.Equal("forbidden", await ReadProblemCodeAsync(otherResponse));

        var updateOwnResponse = await patientAClient.PutAsJsonAsync($"/api/customers/{patientAProfile}", new
        {
            email = patientA.Email,
            firstName = "Updated",
            lastName = "Name",
            phoneNumber = "0820000000",
        });
        Assert.Equal(HttpStatusCode.OK, updateOwnResponse.StatusCode);
        var updatedBody = await ReadJsonAsync(updateOwnResponse);
        Assert.Equal("Updated", updatedBody["firstName"]!.GetValue<string>());
        Assert.Equal("0820000000", updatedBody["phoneNumber"]!.GetValue<string>());
        Assert.Null(updatedBody["isActive"]);

        var updateOtherResponse = await patientAClient.PutAsJsonAsync($"/api/customers/{patientBProfile}", new
        {
            email = patientA.Email,
            firstName = "Hacker",
            lastName = "Name",
        });
        Assert.Equal(HttpStatusCode.Forbidden, updateOtherResponse.StatusCode);

        var adminViewResponse = await admin.GetAsync($"/api/customers/{patientAProfile}");
        Assert.Equal(HttpStatusCode.OK, adminViewResponse.StatusCode);
        var adminViewBody = await ReadJsonAsync(adminViewResponse);
        Assert.NotNull(adminViewBody["userId"]);
        Assert.True(adminViewBody["isActive"]!.GetValue<bool>());
        Assert.NotNull(adminViewBody["createdAtUtc"]);

        var doctorId = await CreateDoctorAsync(admin, "doctor.viewer@appointmed.test");
        using var doctorLoginClient = context.Factory.CreateClient();
        var doctorTokens = await LoginSuccessAsync(doctorLoginClient, "doctor.viewer@appointmed.test");
        using var doctorClient = CreateClientWithToken(context.Factory, doctorTokens.AccessToken);

        var doctorViewResponse = await doctorClient.GetAsync($"/api/customers/{patientAProfile}");
        Assert.Equal(HttpStatusCode.OK, doctorViewResponse.StatusCode);
        var doctorViewBody = await ReadJsonAsync(doctorViewResponse);
        Assert.Equal(patientAProfile, Guid.Parse(doctorViewBody["id"]!.GetValue<string>()));
        Assert.NotNull(doctorViewBody["firstName"]);
        Assert.NotNull(doctorViewBody["phoneNumber"]);
        Assert.Null(doctorViewBody["isActive"]);
        Assert.Null(doctorViewBody["createdAtUtc"]);

        var doctorUpdateResponse = await doctorClient.PutAsJsonAsync($"/api/customers/{patientAProfile}", new
        {
            email = patientA.Email,
            firstName = "Doctor",
            lastName = "Edit",
        });
        Assert.Equal(HttpStatusCode.Forbidden, doctorUpdateResponse.StatusCode);
        Assert.NotEqual(Guid.Empty, doctorId);

        using var unauthenticated = context.Factory.CreateClient();
        var unauthenticatedResponse = await unauthenticated.GetAsync("/api/customers/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticatedResponse.StatusCode);
    }

    [Fact]
    public async Task SearchCustomers_PaginatesFilters_AndRequiresReadPermission()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();

        for (var index = 1; index <= 3; index++)
        {
            var response = await admin.PostAsJsonAsync("/api/customers", new
            {
                email = $"search.customer{index}@appointmed.test",
                firstName = $"Search{index}",
                lastName = "Customer",
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        await RegisterSuccessAsync(anonymous, "registered.search@appointmed.test");

        var firstPageResponse = await admin.GetAsync("/api/customers?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, firstPageResponse.StatusCode);
        var firstPage = await ReadJsonAsync(firstPageResponse);
        Assert.Equal(2, firstPage["items"]!.AsArray().Count);
        Assert.Equal(1, firstPage["page"]!.GetValue<int>());
        Assert.Equal(2, firstPage["pageSize"]!.GetValue<int>());
        Assert.Equal(4, firstPage["totalCount"]!.GetValue<int>());
        Assert.Equal(2, firstPage["totalPages"]!.GetValue<int>());
        Assert.True(firstPage["hasNextPage"]!.GetValue<bool>());
        Assert.False(firstPage["hasPreviousPage"]!.GetValue<bool>());

        var secondPageResponse = await admin.GetAsync("/api/customers?page=2&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);
        var secondPage = await ReadJsonAsync(secondPageResponse);
        Assert.Equal(2, secondPage["items"]!.AsArray().Count);
        Assert.True(secondPage["hasPreviousPage"]!.GetValue<bool>());
        Assert.False(secondPage["hasNextPage"]!.GetValue<bool>());

        var filteredResponse = await admin.GetAsync("/api/customers?search=Search2&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, filteredResponse.StatusCode);
        var filtered = await ReadJsonAsync(filteredResponse);
        Assert.Equal(1, filtered["totalCount"]!.GetValue<int>());
        Assert.Equal("search.customer2@appointmed.test", filtered["items"]![0]!["email"]!.GetValue<string>());

        var invalidPagination = await admin.GetAsync("/api/customers?page=0&pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPagination.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidPagination));

        var patientTokens = await RegisterSuccessAsync(anonymous, "patient.search@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patientTokens.AccessToken);
        var forbiddenResponse = await patientClient.GetAsync("/api/customers");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);
    }

    [Fact]
    public async Task CustomerAccessAndChanges_AreWrittenToAuditLog()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "audit.patient@appointmed.test");
        var customerId = await GetMyProfileAsync(context.Factory, patient);

        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);
        var viewResponse = await patientClient.GetAsync($"/api/customers/{customerId}");
        Assert.Equal(HttpStatusCode.OK, viewResponse.StatusCode);

        var updateResponse = await patientClient.PutAsJsonAsync($"/api/customers/{customerId}", new
        {
            email = patient.Email,
            firstName = "Audited",
            lastName = "Patient",
            phoneNumber = "0821112222",
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        var searchResponse = await admin.GetAsync("/api/customers?search=Audited");
        Assert.Equal(HttpStatusCode.OK, searchResponse.StatusCode);

        var adminCreateResponse = await admin.PostAsJsonAsync("/api/customers", new
        {
            email = "audit.created@appointmed.test",
            firstName = "Audit",
            lastName = "Created",
        });
        Assert.Equal(HttpStatusCode.Created, adminCreateResponse.StatusCode);
        var adminCreatedId = Guid.Parse((await ReadJsonAsync(adminCreateResponse))["id"]!.GetValue<string>());

        await using var db = CreateContext();
        var logs = await db.AuditLogs
            .Where(log => log.EntityName == nameof(Customer) && log.EntityId == customerId.ToString())
            .OrderBy(log => log.CreatedAtUtc)
            .ToListAsync();

        Assert.Contains(logs, log => log.Action == "customer_profile_viewed" && log.UserId == patient.UserId);
        var updateLog = Assert.Single(logs, log => log.Action == "customer_profile_updated");
        Assert.Equal(patient.UserId, updateLog.UserId);
        Assert.NotNull(updateLog.OldValues);
        Assert.NotNull(updateLog.NewValues);
        Assert.Contains("Test", updateLog.OldValues);
        Assert.Contains("Audited", updateLog.NewValues);
        Assert.Contains("0821112222", updateLog.NewValues);
        Assert.False(string.IsNullOrWhiteSpace(updateLog.CorrelationId));

        var searchLog = await db.AuditLogs.SingleAsync(log =>
            log.EntityName == nameof(Customer) &&
            log.EntityId == "search" &&
            log.Action == "customer_search_performed");
        Assert.Equal(context.Tokens.UserId, searchLog.UserId);
        Assert.NotNull(searchLog.NewValues);
        Assert.Contains("Audited", searchLog.NewValues);

        var createLog = await db.AuditLogs.SingleAsync(log =>
            log.EntityName == nameof(Customer) &&
            log.Action == "customer_profile_created" &&
            log.EntityId == adminCreatedId.ToString());
        Assert.Equal(context.Tokens.UserId, createLog.UserId);
        Assert.NotNull(createLog.NewValues);
        Assert.Contains("audit.created@appointmed.test", createLog.NewValues);
    }

    private static async Task<Guid> GetMyProfileAsync(AppointMedApiFactory factory, AuthTokens tokens)
    {
        using var client = factory.CreateClient();
        UseToken(client, tokens.AccessToken);
        var response = await client.GetAsync("/api/customers/me");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        return Guid.Parse(body["id"]!.GetValue<string>());
    }
}
