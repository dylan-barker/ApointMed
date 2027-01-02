using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Nodes;
using AppointMed.Api.Infrastructure.Notifications;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace AppointMed.Tests.Integration;

public abstract class AuthenticationTestBase : DatabaseTestBase
{
    protected const string DefaultPassword = "Patient#Passw0rd!";
    protected const string JwtSigningKey = "integration-test-signing-key-that-is-long-enough-1234567890";
    protected const string JwtIssuer = "AppointMed.Tests";
    protected const string JwtAudience = "AppointMed.Tests.Client";

    protected AuthenticationTestBase(PostgresFixture postgres)
        : base(postgres)
    {
    }

    protected AppointMedApiFactory CreateFactory(
        IReadOnlyDictionary<string, string?>? overrides = null,
        Action<IServiceCollection>? configureServices = null)
    {
        var configuration = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ConnectionString,
            ["Jwt:SigningKey"] = JwtSigningKey,
            ["Jwt:Issuer"] = JwtIssuer,
            ["Jwt:Audience"] = JwtAudience,
            ["Smtp:Host"] = "localhost",
            ["AuthRateLimiting:PermitLimit"] = "500",
        };

        if (overrides is not null)
        {
            foreach (var pair in overrides)
            {
                configuration[pair.Key] = pair.Value;
            }
        }

        return AppointMedApiFactory.WithConfiguration(configuration, "Testing", configureServices);
    }

    protected (AppointMedApiFactory Factory, TestEmailSender Emails) CreateFactoryWithEmail(
        IReadOnlyDictionary<string, string?>? overrides = null)
    {
        var sender = new TestEmailSender();
        var factory = CreateFactory(overrides, services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(sender);
        });

        return (factory, sender);
    }

    protected static Task<HttpResponseMessage> RegisterAsync(
        HttpClient client,
        string email,
        string password = DefaultPassword,
        bool privacyConsent = true,
        string firstName = "Test",
        string lastName = "Patient") =>
        client.PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password,
            firstName,
            lastName,
            privacyConsent,
        });

    protected static async Task<AuthTokens> RegisterSuccessAsync(
        HttpClient client,
        string email,
        string password = DefaultPassword)
    {
        var response = await RegisterAsync(client, email, password);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJsonAsync(response);
        return ToAuthTokens(body, email);
    }

    protected static Task<HttpResponseMessage> LoginAsync(
        HttpClient client,
        string email,
        string password) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password });

    protected static async Task<AuthTokens> LoginSuccessAsync(
        HttpClient client,
        string email,
        string password = DefaultPassword)
    {
        var response = await LoginAsync(client, email, password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadJsonAsync(response);
        return ToAuthTokens(body, email);
    }

    protected static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken) =>
        client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken });

    protected static Task<HttpResponseMessage> ForgotPasswordAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync("/api/auth/forgot-password", new { email });

    protected static Task<HttpResponseMessage> ResetPasswordAsync(
        HttpClient client,
        string email,
        string token,
        string newPassword) =>
        client.PostAsJsonAsync("/api/auth/reset-password", new { email, token, newPassword });

    protected static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonNode.Parse(json) ?? throw new InvalidOperationException("Response body was empty.");
    }

    protected static async Task<string?> ReadProblemCodeAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(content))
        {
            return null;
        }

        var body = JsonNode.Parse(content);
        return body?["code"]?.GetValue<string>();
    }

    protected static string CreateJwt(
        Guid userId,
        DateTimeOffset expiresAtUtc,
        string signingKey = JwtSigningKey,
        string issuer = JwtIssuer,
        string audience = JwtAudience)
    {
        var claims = new[]
        {
            new Claim("sub", userId.ToString()),
            new Claim("role", "Patient"),
            new Claim("permission", "profile.manage-own"),
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: expiresAtUtc.UtcDateTime.AddMinutes(-5),
            expires: expiresAtUtc.UtcDateTime,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    protected static string ExtractTokenFromResetLink(string text)
    {
        var start = text.IndexOf('?');
        if (start < 0)
        {
            throw new InvalidOperationException("The reset text did not contain a link.");
        }

        var queryStart = start + 1;
        var queryEnd = text.IndexOfAny([' ', '\r', '\n', '\t'], queryStart);
        var query = queryEnd < 0 ? text[queryStart..] : text[queryStart..queryEnd];
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2 && parts[0] == "token")
            {
                return Uri.UnescapeDataString(parts[1]);
            }
        }

        throw new InvalidOperationException("The reset link did not contain a token.");
    }

    private static AuthTokens ToAuthTokens(JsonNode body, string email)
    {
        return new AuthTokens(
            body["accessToken"]!.GetValue<string>(),
            body["refreshToken"]!.GetValue<string>(),
            Guid.Parse(body["user"]!["id"]!.GetValue<string>()),
            email);
    }
}

public sealed record AuthTokens(string AccessToken, string RefreshToken, Guid UserId, string Email);
