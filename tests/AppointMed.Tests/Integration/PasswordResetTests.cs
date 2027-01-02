using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class PasswordResetTests : AuthenticationTestBase
{
    private const string NewPassword = "New#PatientPassw0rd!";

    public PasswordResetTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task ForgotPassword_DoesNotRevealAccountExistence_AndEmailsResetLink()
    {
        const string email = "forgot.patient@appointmed.test";
        var (factory, emails) = CreateFactoryWithEmail();
        await using var _ = factory;
        using var client = factory.CreateClient();
        await RegisterSuccessAsync(client, email);

        var existing = await ForgotPasswordAsync(client, email);
        var unknown = await ForgotPasswordAsync(client, "unknown.patient@appointmed.test");

        Assert.Equal(HttpStatusCode.NoContent, existing.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, unknown.StatusCode);
        Assert.Equal(string.Empty, await existing.Content.ReadAsStringAsync());
        Assert.Equal(string.Empty, await unknown.Content.ReadAsStringAsync());

        var message = Assert.Single(emails.Messages);
        Assert.Equal(email, message.To);
        Assert.Contains("appointmed://reset-password?", message.TextBody);
        Assert.Contains("token=", message.TextBody);
        Assert.False(string.IsNullOrWhiteSpace(ExtractTokenFromResetLink(message.TextBody)));
    }

    [Fact]
    public async Task ResetPassword_UsesSingleUseToken_AndRevokesExistingSessions()
    {
        const string email = "reset.patient@appointmed.test";
        var (factory, emails) = CreateFactoryWithEmail();
        await using var _ = factory;
        using var client = factory.CreateClient();
        var registered = await RegisterSuccessAsync(client, email);

        var forgot = await ForgotPasswordAsync(client, email);
        Assert.Equal(HttpStatusCode.NoContent, forgot.StatusCode);
        var token = ExtractTokenFromResetLink(Assert.Single(emails.Messages).TextBody);

        var resetRequestedAtUtc = DateTime.UtcNow;
        var reset = await ResetPasswordAsync(client, email, token, NewPassword);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        var oldPassword = await LoginAsync(client, email, DefaultPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);

        var newPassword = await LoginAsync(client, email, NewPassword);
        Assert.Equal(HttpStatusCode.OK, newPassword.StatusCode);

        var refreshedWithOldSession = await RefreshAsync(client, registered.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshedWithOldSession.StatusCode);

        var reuse = await ResetPasswordAsync(client, email, token, "Another#PatientPassw0rd!");
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
        Assert.Equal("invalid_reset_token", await ReadProblemCodeAsync(reuse));

        await using var db = CreateContext();
        var tokensBeforeReset = await db.RefreshTokens
            .Where(row => row.UserId == registered.UserId && row.CreatedAtUtc <= resetRequestedAtUtc)
            .ToListAsync();
        Assert.NotEmpty(tokensBeforeReset);
        Assert.All(tokensBeforeReset, row => Assert.NotNull(row.RevokedAtUtc));
    }

    [Fact]
    public async Task ResetPassword_WithInvalidToken_ReturnsInvalidResetToken()
    {
        var (factory, emails) = CreateFactoryWithEmail();
        await using var _ = factory;
        using var client = factory.CreateClient();
        await RegisterSuccessAsync(client, "bad.token@appointmed.test");

        var invalidToken = await ResetPasswordAsync(client, "bad.token@appointmed.test", "invalid-token", NewPassword);
        var unknownUser = await ResetPasswordAsync(client, "nobody@appointmed.test", "invalid-token", NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, invalidToken.StatusCode);
        Assert.Equal("invalid_reset_token", await ReadProblemCodeAsync(invalidToken));
        Assert.Equal(HttpStatusCode.BadRequest, unknownUser.StatusCode);
        Assert.Equal("invalid_reset_token", await ReadProblemCodeAsync(unknownUser));
        Assert.Empty(emails.Messages);
    }

    [Fact]
    public async Task ResetPassword_WithExpiredToken_IsRejected()
    {
        const string email = "expired.reset@appointmed.test";
        var (factory, emails) = CreateFactoryWithEmail(new Dictionary<string, string?>
        {
            ["PasswordReset:TokenLifetimeMinutes"] = "-1",
        });
        await using var _ = factory;
        using var client = factory.CreateClient();
        await RegisterSuccessAsync(client, email);

        var forgot = await ForgotPasswordAsync(client, email);
        Assert.Equal(HttpStatusCode.NoContent, forgot.StatusCode);
        var token = ExtractTokenFromResetLink(Assert.Single(emails.Messages).TextBody);

        var reset = await ResetPasswordAsync(client, email, token, NewPassword);

        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        Assert.Equal("invalid_reset_token", await ReadProblemCodeAsync(reset));
    }

    [Fact]
    public async Task ResetPassword_WithWeakNewPassword_ReturnsValidationProblem()
    {
        const string email = "weak.reset@appointmed.test";
        var (factory, emails) = CreateFactoryWithEmail();
        await using var _ = factory;
        using var client = factory.CreateClient();
        await RegisterSuccessAsync(client, email);
        await ForgotPasswordAsync(client, email);
        var token = ExtractTokenFromResetLink(Assert.Single(emails.Messages).TextBody);

        var reset = await ResetPasswordAsync(client, email, token, "weak");

        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(reset));
    }
}
