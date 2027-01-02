using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AppointMed.Api.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class AuthenticationFlowTests : AuthenticationTestBase
{
    public AuthenticationFlowTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Register_WithPrivacyConsent_CreatesPatientCustomerAndTokens()
    {
        const string email = "new.patient@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await RegisterAsync(client, email);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(body["accessToken"]?.GetValue<string>()));
        Assert.False(string.IsNullOrWhiteSpace(body["refreshToken"]?.GetValue<string>()));
        Assert.Equal("Bearer", body["tokenType"]?.GetValue<string>());
        var roles = body["user"]!["roles"]!.AsArray().Select(node => node!.GetValue<string>()).ToArray();
        Assert.Equal(["Patient"], roles);
        Assert.Equal(email, body["user"]!["email"]?.GetValue<string>());
        var refreshToken = body["refreshToken"]!.GetValue<string>();

        await using var db = CreateContext();
        var user = await db.Users.SingleAsync(candidate => candidate.Email == email);
        Assert.True(user.IsActive);
        Assert.NotEqual(DefaultPassword, user.PasswordHash);
        Assert.NotNull(user.PrivacyConsentAtUtc);
        Assert.Equal("1.0", user.PrivacyConsentVersion);
        Assert.True(await db.Customers.AnyAsync(customer => customer.UserId == user.Id));
        Assert.True(await db.UserRoles.AnyAsync(
            userRole => userRole.UserId == user.Id && userRole.RoleId == SeedData.PatientRoleId));
        Assert.True(await db.AuditLogs.AnyAsync(log =>
            log.UserId == user.Id && log.Action == "privacy_consent_recorded"));
        Assert.True(await db.RefreshTokens.AnyAsync(token =>
            token.UserId == user.Id && token.TokenHash != refreshToken && token.FamilyId != Guid.Empty));
    }

    [Fact]
    public async Task Register_WithoutPrivacyConsent_ReturnsValidationProblem()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await RegisterAsync(client, "no.consent@appointmed.test", privacyConsent: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("validation_failed", body["code"]?.GetValue<string>());
        Assert.NotNull(body["errors"]?["PrivacyConsent"]);

        await using var db = CreateContext();
        Assert.False(await db.Users.AnyAsync(user => user.Email == "no.consent@appointmed.test"));
    }

    [Theory]
    [InlineData("short")]
    [InlineData("alllowercase#123")]
    [InlineData("ALLUPPERCASE#123")]
    [InlineData("NoDigitsHere#Abc")]
    [InlineData("NoSpecialHere123")]
    public async Task Register_WithWeakPassword_ReturnsValidationProblem(string password)
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await RegisterAsync(client, "weak@appointmed.test", password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(response));

        await using var db = CreateContext();
        Assert.False(await db.Users.AnyAsync(user => user.Email == "weak@appointmed.test"));
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var first = await RegisterAsync(client, "duplicate@appointmed.test");
        var second = await RegisterAsync(client, "DUPLICATE@appointmed.test");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("email_already_registered", await ReadProblemCodeAsync(second));

        await using var db = CreateContext();
        Assert.Equal(1, await db.Users.CountAsync(user => user.Email == "duplicate@appointmed.test"));
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokensAndUpdatesLastLogin()
    {
        const string email = "login.patient@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await RegisterSuccessAsync(client, email);

        var response = await LoginAsync(client, email, DefaultPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(body["accessToken"]?.GetValue<string>()));
        Assert.False(string.IsNullOrWhiteSpace(body["refreshToken"]?.GetValue<string>()));

        await using var db = CreateContext();
        var user = await db.Users.SingleAsync(candidate => candidate.Email == email);
        Assert.NotNull(user.LastLoginAtUtc);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsGenericUnauthorized()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await RegisterSuccessAsync(client, "invalid.login@appointmed.test");

        var wrongPassword = await LoginAsync(client, "invalid.login@appointmed.test", "Wrong#Password123");
        var unknownEmail = await LoginAsync(client, "unknown@appointmed.test", "Wrong#Password123");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        Assert.Equal("invalid_credentials", await ReadProblemCodeAsync(wrongPassword));
        Assert.Equal("invalid_credentials", await ReadProblemCodeAsync(unknownEmail));
    }

    [Fact]
    public async Task Me_RequiresValidAccessToken_AndReturnsOwnInformation()
    {
        const string email = "me.patient@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var tokens = await RegisterSuccessAsync(client, email);

        var anonymous = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal("unauthorized", await ReadProblemCodeAsync(anonymous));

        using var authenticated = factory.CreateClient();
        authenticated.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var response = await authenticated.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal(tokens.UserId, Guid.Parse(body["id"]!.GetValue<string>()));
        Assert.Equal(email, body["email"]?.GetValue<string>());
        Assert.Equal(["Patient"], body["roles"]!.AsArray().Select(node => node!.GetValue<string>()).ToArray());
        Assert.Contains("profile.manage-own", body["permissions"]!.AsArray().Select(node => node!.GetValue<string>()));
        Assert.NotNull(body["privacyConsentAtUtc"]);

        using var expiredClient = factory.CreateClient();
        expiredClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateJwt(tokens.UserId, DateTimeOffset.UtcNow.AddMinutes(-5)));
        var expired = await expiredClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);

        using var tamperedClient = factory.CreateClient();
        tamperedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateJwt(tokens.UserId, DateTimeOffset.UtcNow.AddMinutes(5), signingKey: "wrong-signing-key-that-is-long-enough-1234567890"));
        var tampered = await tamperedClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, tampered.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_RejectsTokenForInactiveUser()
    {
        const string email = "inactive.patient@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var tokens = await RegisterSuccessAsync(client, email);

        await using (var db = CreateContext())
        {
            var user = await db.Users.SingleAsync(candidate => candidate.Email == email);
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        using var authenticated = factory.CreateClient();
        authenticated.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var response = await authenticated.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_RevokesOwnFamily_AndCannotRevokeAnotherUsersSession()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var first = await RegisterSuccessAsync(client, "first.logout@appointmed.test");
        var second = await RegisterSuccessAsync(client, "second.logout@appointmed.test");

        using var firstClient = factory.CreateClient();
        firstClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", first.AccessToken);
        var crossUser = await firstClient.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = second.RefreshToken });
        Assert.Equal(HttpStatusCode.Forbidden, crossUser.StatusCode);
        Assert.Equal("forbidden", await ReadProblemCodeAsync(crossUser));

        var secondRefreshStillWorks = await RefreshAsync(client, second.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, secondRefreshStillWorks.StatusCode);

        var logout = await firstClient.PostAsJsonAsync(
            "/api/auth/logout",
            new { refreshToken = first.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var refreshAfterLogout = await RefreshAsync(client, first.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterLogout.StatusCode);
        Assert.Equal("invalid_refresh_token", await ReadProblemCodeAsync(refreshAfterLogout));
    }
}
