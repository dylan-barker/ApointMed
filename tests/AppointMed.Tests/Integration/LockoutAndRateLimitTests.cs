using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AppointMed.Tests.Integration;

public class LockoutAndRateLimitTests : AuthenticationTestBase
{
    public LockoutAndRateLimitTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Login_LocksAccountAfterRepeatedFailures()
    {
        const string email = "lockout.patient@appointmed.test";
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await RegisterSuccessAsync(client, email);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var failed = await LoginAsync(client, email, $"Wrong#Passw0rd{attempt}!");
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var lockedOut = await LoginAsync(client, email, DefaultPassword);
        Assert.Equal(HttpStatusCode.Unauthorized, lockedOut.StatusCode);
        Assert.Equal("account_locked", await ReadProblemCodeAsync(lockedOut));

        await using var db = CreateContext();
        var user = await db.Users.SingleAsync(candidate => candidate.Email == email);
        Assert.NotNull(user.LockoutEnd);
        Assert.True(user.LockoutEnd > DateTimeOffset.UtcNow);
        Assert.Equal(0, user.AccessFailedCount);
    }

    [Fact]
    public async Task AuthenticationEndpoints_UseStricterRateLimit()
    {
        await using var factory = CreateFactory(new Dictionary<string, string?>
        {
            ["AuthRateLimiting:PermitLimit"] = "2",
            ["AuthRateLimiting:WindowSeconds"] = "60",
        });
        using var client = factory.CreateClient();

        var first = await LoginAsync(client, "unknown@appointmed.test", "Wrong#Passw0rd!");
        var second = await LoginAsync(client, "unknown@appointmed.test", "Wrong#Passw0rd!");
        var third = await LoginAsync(client, "unknown@appointmed.test", "Wrong#Passw0rd!");
        var publicSample = await client.GetAsync("/api/samples/greeting?name=Thandi");

        Assert.Equal(HttpStatusCode.Unauthorized, first.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Equal("application/problem+json", third.Content.Headers.ContentType?.MediaType);
        Assert.Equal("rate_limit_exceeded", await ReadProblemCodeAsync(third));
        Assert.Equal(HttpStatusCode.OK, publicSample.StatusCode);
    }

    [Fact]
    public async Task IdentityOptions_ConfigurePasswordAndLockoutRules()
    {
        await using var factory = CreateFactory();
        using var scope = factory.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<IOptions<IdentityOptions>>().Value;

        Assert.Equal(12, options.Password.RequiredLength);
        Assert.True(options.Password.RequireDigit);
        Assert.True(options.Password.RequireLowercase);
        Assert.True(options.Password.RequireUppercase);
        Assert.True(options.Password.RequireNonAlphanumeric);
        Assert.True(options.Lockout.AllowedForNewUsers);
        Assert.Equal(5, options.Lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(15), options.Lockout.DefaultLockoutTimeSpan);
        Assert.True(options.User.RequireUniqueEmail);
    }
}
