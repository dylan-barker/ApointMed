using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class RefreshTokenTests : AuthenticationTestBase
{
    public RefreshTokenTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Refresh_RotatesToken_AndReplayRevokesWholeFamily()
    {
        const string email = "rotate.patient@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var initial = await RegisterSuccessAsync(client, email);

        var firstRefresh = await RefreshAsync(client, initial.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, firstRefresh.StatusCode);
        var rotatedBody = await ReadJsonAsync(firstRefresh);
        var rotatedRefreshToken = rotatedBody["refreshToken"]!.GetValue<string>();
        var rotatedAccessToken = rotatedBody["accessToken"]!.GetValue<string>();
        Assert.NotEqual(initial.RefreshToken, rotatedRefreshToken);
        Assert.NotEqual(initial.AccessToken, rotatedAccessToken);

        using (var rotatedClient = factory.CreateClient())
        {
            rotatedClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", rotatedAccessToken);
            var me = await rotatedClient.GetAsync("/api/auth/me");
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        }

        var replay = await RefreshAsync(client, initial.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        Assert.Equal("invalid_refresh_token", await ReadProblemCodeAsync(replay));

        await using (var db = CreateContext())
        {
            var tokens = await db.RefreshTokens.Where(token => token.UserId == initial.UserId).ToListAsync();
            Assert.Equal(2, tokens.Count);
            Assert.All(tokens, token => Assert.NotNull(token.RevokedAtUtc));
        }

        var refreshAfterReplay = await RefreshAsync(client, rotatedRefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshAfterReplay.StatusCode);
    }

    [Fact]
    public async Task Refresh_ExpiredToken_ReturnsUnauthorized()
    {
        const string email = "expired.refresh@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var initial = await RegisterSuccessAsync(client, email);

        await using (var db = CreateContext())
        {
            var past = DateTime.UtcNow.AddDays(-2);
            await db.RefreshTokens
                .Where(token => token.UserId == initial.UserId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(token => token.CreatedAtUtc, past)
                    .SetProperty(token => token.ExpiresAtUtc, past.AddDays(1)));
        }

        var response = await RefreshAsync(client, initial.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_refresh_token", await ReadProblemCodeAsync(response));
    }

    [Fact]
    public async Task Refresh_UnknownToken_ReturnsUnauthorized()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await RefreshAsync(client, "not-a-real-refresh-token");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("invalid_refresh_token", await ReadProblemCodeAsync(response));
    }

    [Fact]
    public async Task Refresh_InactiveUser_RevokesFamilyAndReturnsUnauthorized()
    {
        const string email = "inactive.refresh@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var initial = await RegisterSuccessAsync(client, email);

        await using (var db = CreateContext())
        {
            var user = await db.Users.SingleAsync(candidate => candidate.Email == email);
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        var response = await RefreshAsync(client, initial.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        await using var verificationDb = CreateContext();
        var tokens = await verificationDb.RefreshTokens
            .Where(token => token.UserId == initial.UserId)
            .ToListAsync();
        Assert.All(tokens, token => Assert.NotNull(token.RevokedAtUtc));
    }
}
