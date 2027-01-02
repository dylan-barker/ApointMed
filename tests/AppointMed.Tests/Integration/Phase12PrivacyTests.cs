using System.Net;
using System.Net.Http.Json;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Privacy;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class Phase12PrivacyTests : Phase4TestBase
{
    public Phase12PrivacyTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Patient_CanExportOwnData_AndExportIsAudited()
    {
        await using var context = await CreateAdminContextAsync();
        var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "phase12.export@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);

        var response = await patientClient.GetAsync("/api/privacy/export");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        var body = await ReadJsonAsync(response);
        Assert.Equal(patient.UserId, Guid.Parse(body["userId"]!.GetValue<string>()));
        Assert.Equal(patient.Email, body["email"]!.GetValue<string>());
        Assert.Equal("1.0", body["privacyConsentVersion"]!.GetValue<string>());
        Assert.NotNull(body["customer"]);
        Assert.NotNull(body["bookings"]);
        Assert.NotNull(body["privacyRequests"]);

        await using var db = CreateContext();
        Assert.True(await db.AuditLogs.AnyAsync(log =>
            log.UserId == patient.UserId && log.Action == "personal_data_exported"));
    }

    [Fact]
    public async Task PrivacyRequests_CanBeSubmittedListedAndResolved()
    {
        await using var context = await CreateAdminContextAsync();
        var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "phase12.privacy@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);

        var submit = await patientClient.PostAsJsonAsync(
            "/api/privacy/requests",
            new { type = "Deletion" });
        Assert.Equal(HttpStatusCode.OK, submit.StatusCode);
        var submitted = await ReadJsonAsync(submit);
        var requestId = Guid.Parse(submitted["id"]!.GetValue<string>());
        Assert.Equal("Deletion", submitted["type"]!.GetValue<string>());
        Assert.Equal("Received", submitted["status"]!.GetValue<string>());

        var duplicate = await patientClient.PostAsJsonAsync(
            "/api/privacy/requests",
            new { type = "Deletion" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal("privacy_request_already_open", await ReadProblemCodeAsync(duplicate));

        var ownList = await patientClient.GetAsync("/api/privacy/requests");
        Assert.Equal(HttpStatusCode.OK, ownList.StatusCode);
        Assert.Single((await ReadJsonAsync(ownList)).AsArray());

        var forbidden = await patientClient.GetAsync("/api/admin/privacy-requests");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var adminList = await context.Client.GetAsync(
            "/api/admin/privacy-requests?status=Received&search=phase12.privacy");
        Assert.Equal(HttpStatusCode.OK, adminList.StatusCode);
        var listed = Assert.Single((await ReadJsonAsync(adminList))["items"]!.AsArray());
        Assert.Equal(requestId, Guid.Parse(listed!["id"]!.GetValue<string>()));
        Assert.Equal(patient.Email, listed["email"]!.GetValue<string>());

        var resolve = await context.Client.PutAsJsonAsync(
            $"/api/admin/privacy-requests/{requestId}",
            new { status = "Completed", resolution = "Deletion completed under the privacy runbook." });
        Assert.Equal(HttpStatusCode.OK, resolve.StatusCode);
        var resolved = await ReadJsonAsync(resolve);
        Assert.Equal("Completed", resolved["status"]!.GetValue<string>());
        Assert.NotNull(resolved["resolvedAtUtc"]);

        var resolveAgain = await context.Client.PutAsJsonAsync(
            $"/api/admin/privacy-requests/{requestId}",
            new { status = "Rejected", resolution = "Duplicate." });
        Assert.Equal(HttpStatusCode.Conflict, resolveAgain.StatusCode);

        var newRequest = await patientClient.PostAsJsonAsync(
            "/api/privacy/requests",
            new { type = "Deletion" });
        Assert.Equal(HttpStatusCode.OK, newRequest.StatusCode);
    }

    [Fact]
    public async Task DataRetention_RemovesOnlyExpiredTokensAndIdempotencyRecords()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var patient = await RegisterSuccessAsync(client, "phase12.retention@appointmed.test");

        await using var db = CreateContext();
        var now = DateTime.UtcNow;
        var expiredToken = new RefreshToken
        {
            UserId = patient.UserId,
            TokenHash = $"expired-{Guid.NewGuid():N}",
            FamilyId = Guid.NewGuid(),
            CreatedAtUtc = now.AddDays(-2),
            UpdatedAtUtc = now.AddDays(-2),
            ExpiresAtUtc = now.AddDays(-1),
        };
        var activeToken = new RefreshToken
        {
            UserId = patient.UserId,
            TokenHash = $"active-{Guid.NewGuid():N}",
            FamilyId = Guid.NewGuid(),
            CreatedAtUtc = now,
            ExpiresAtUtc = now.AddDays(1),
        };
        var expiredIdempotency = new IdempotencyRecord
        {
            UserId = patient.UserId,
            Endpoint = "/api/bookings",
            IdempotencyKey = $"expired-{Guid.NewGuid():N}",
            RequestHash = new string('a', 64),
            CreatedAtUtc = now.AddDays(-2),
            UpdatedAtUtc = now.AddDays(-2),
            ExpiresAtUtc = now.AddDays(-1),
        };
        var activeIdempotency = new IdempotencyRecord
        {
            UserId = patient.UserId,
            Endpoint = "/api/bookings",
            IdempotencyKey = $"active-{Guid.NewGuid():N}",
            RequestHash = new string('b', 64),
            ExpiresAtUtc = now.AddDays(1),
        };
        db.RefreshTokens.AddRange(expiredToken, activeToken);
        db.IdempotencyRecords.AddRange(expiredIdempotency, activeIdempotency);
        await db.SaveChangesAsync();

        var retention = new DataRetentionService(db, TimeProvider.System);
        var result = await retention.RetainAsync(CancellationToken.None);

        Assert.Equal(1, result.DeletedRefreshTokens);
        Assert.Equal(1, result.DeletedIdempotencyRecords);
        Assert.False(await db.RefreshTokens.AnyAsync(token => token.Id == expiredToken.Id));
        Assert.True(await db.RefreshTokens.AnyAsync(token => token.Id == activeToken.Id));
        Assert.False(await db.IdempotencyRecords.AnyAsync(record => record.Id == expiredIdempotency.Id));
        Assert.True(await db.IdempotencyRecords.AnyAsync(record => record.Id == activeIdempotency.Id));
    }

    [Fact]
    public async Task Readiness_ChecksTheDatabase()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
