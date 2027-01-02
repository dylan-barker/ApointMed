using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AppointMed.Api.Infrastructure.Authentication;
using Xunit;

namespace AppointMed.Tests.Integration;

public class Phase11WebAuthTests : AuthenticationTestBase
{
    public Phase11WebAuthTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task WebRegister_SetsSecureSessionCookiesAndOmitsRefreshToken()
    {
        await using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await RegisterWebAsync(client, "phase11.web.register@appointmed.test");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(body["accessToken"]?.GetValue<string>()));
        Assert.Null(body["refreshToken"]);
        Assert.Null(body["refreshTokenExpiresAtUtc"]);
        var cookies = ReadCookieValues(response);
        Assert.Contains(WebAuthDefaults.RefreshCookieName, cookies.Keys);
        Assert.Contains(WebAuthDefaults.CsrfCookieName, cookies.Keys);
        AssertSessionCookieAttributes(response, WebAuthDefaults.RefreshCookieName);
        AssertSessionCookieAttributes(response, WebAuthDefaults.CsrfCookieName);
    }

    [Fact]
    public async Task WebLogin_SetsSecureSessionCookiesAndOmitsRefreshToken()
    {
        const string email = "phase11.web.login@appointmed.test";
        await using var factory = CreateFactory();
        using var mobile = factory.CreateClient();
        await RegisterSuccessAsync(mobile, email);
        using var web = factory.CreateClient();

        var response = await web.PostAsJsonAsync(
            "/api/auth/web/login",
            new { email, password = DefaultPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.False(string.IsNullOrWhiteSpace(body["accessToken"]?.GetValue<string>()));
        Assert.Null(body["refreshToken"]);
        Assert.Null(body["refreshTokenExpiresAtUtc"]);
        Assert.Contains(WebAuthDefaults.RefreshCookieName, ReadCookieValues(response).Keys);
        Assert.Contains(WebAuthDefaults.CsrfCookieName, ReadCookieValues(response).Keys);
    }

    [Fact]
    public async Task WebRefresh_RequiresCsrfAndRotatesCookie()
    {
        await using var factory = CreateFactory();
        var session = await RegisterWebSessionAsync(factory, "phase11.web.refresh@appointmed.test");
        using var client = factory.CreateClient();

        using var missingCsrf = CreateRequest(
            HttpMethod.Post,
            "/api/auth/web/refresh",
            session.Cookies);
        var missingCsrfResponse = await client.SendAsync(missingCsrf);
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrfResponse.StatusCode);
        Assert.Equal("csrf_validation_failed", await ReadProblemCodeAsync(missingCsrfResponse));

        using var valid = CreateRequest(
            HttpMethod.Post,
            "/api/auth/web/refresh",
            session.Cookies,
            csrfToken: session.Cookies[WebAuthDefaults.CsrfCookieName]);
        var validResponse = await client.SendAsync(valid);
        Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
        var validBody = await ReadJsonAsync(validResponse);
        Assert.False(string.IsNullOrWhiteSpace(validBody["accessToken"]?.GetValue<string>()));
        Assert.Null(validBody["refreshToken"]);
        var rotatedCookies = ReadCookieValues(validResponse);
        Assert.Contains(WebAuthDefaults.RefreshCookieName, rotatedCookies.Keys);
        Assert.NotEqual(
            session.Cookies[WebAuthDefaults.RefreshCookieName],
            rotatedCookies[WebAuthDefaults.RefreshCookieName]);
        Assert.DoesNotContain(WebAuthDefaults.CsrfCookieName, rotatedCookies.Keys);

        using var replay = CreateRequest(
            HttpMethod.Post,
            "/api/auth/web/refresh",
            session.Cookies,
            csrfToken: session.Cookies[WebAuthDefaults.CsrfCookieName]);
        var replayResponse = await client.SendAsync(replay);
        Assert.Equal(HttpStatusCode.Unauthorized, replayResponse.StatusCode);
        Assert.Equal("invalid_refresh_token", await ReadProblemCodeAsync(replayResponse));
    }

    [Fact]
    public async Task WebCsrf_RequiresRefreshCookieAndReturnsStableToken()
    {
        await using var factory = CreateFactory();
        var session = await RegisterWebSessionAsync(factory, "phase11.web.csrf@appointmed.test");
        using var client = factory.CreateClient();

        using var withoutSession = CreateRequest(HttpMethod.Get, "/api/auth/web/csrf");
        var unauthorized = await client.SendAsync(withoutSession);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Equal("invalid_refresh_token", await ReadProblemCodeAsync(unauthorized));

        var refreshOnly = new Dictionary<string, string>
        {
            [WebAuthDefaults.RefreshCookieName] = session.Cookies[WebAuthDefaults.RefreshCookieName],
        };
        using var firstRequest = CreateRequest(HttpMethod.Get, "/api/auth/web/csrf", refreshOnly);
        var firstResponse = await client.SendAsync(firstRequest);
        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        var firstToken = (await ReadJsonAsync(firstResponse))["csrfToken"]!.GetValue<string>();
        Assert.False(string.IsNullOrWhiteSpace(firstToken));
        var issuedCookies = ReadCookieValues(firstResponse);
        Assert.Equal(firstToken, issuedCookies[WebAuthDefaults.CsrfCookieName]);

        var withCsrf = new Dictionary<string, string>(refreshOnly)
        {
            [WebAuthDefaults.CsrfCookieName] = firstToken,
        };
        using var secondRequest = CreateRequest(HttpMethod.Get, "/api/auth/web/csrf", withCsrf);
        var secondResponse = await client.SendAsync(secondRequest);
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
        Assert.Equal(firstToken, (await ReadJsonAsync(secondResponse))["csrfToken"]!.GetValue<string>());
        Assert.Empty(ReadCookieValues(secondResponse));
    }

    [Fact]
    public async Task WebLogout_RequiresCsrfClearsCookiesAndRevokesSession()
    {
        await using var factory = CreateFactory();
        var session = await RegisterWebSessionAsync(factory, "phase11.web.logout@appointmed.test");
        using var client = factory.CreateClient();
        var csrfToken = session.Cookies[WebAuthDefaults.CsrfCookieName];

        using var missingCsrf = CreateRequest(
            HttpMethod.Post,
            "/api/auth/web/logout",
            session.Cookies,
            accessToken: session.AccessToken);
        var missingCsrfResponse = await client.SendAsync(missingCsrf);
        Assert.Equal(HttpStatusCode.Forbidden, missingCsrfResponse.StatusCode);
        Assert.Equal("csrf_validation_failed", await ReadProblemCodeAsync(missingCsrfResponse));

        using var valid = CreateRequest(
            HttpMethod.Post,
            "/api/auth/web/logout",
            session.Cookies,
            csrfToken: csrfToken,
            accessToken: session.AccessToken);
        var logoutResponse = await client.SendAsync(valid);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        var setCookies = logoutResponse.Headers.GetValues("Set-Cookie").ToArray();
        Assert.Contains(setCookies, header =>
            header.StartsWith($"{WebAuthDefaults.RefreshCookieName}=;", StringComparison.Ordinal));
        Assert.Contains(setCookies, header =>
            header.StartsWith($"{WebAuthDefaults.CsrfCookieName}=;", StringComparison.Ordinal));

        using var refresh = CreateRequest(
            HttpMethod.Post,
            "/api/auth/web/refresh",
            session.Cookies,
            csrfToken: csrfToken);
        var refreshResponse = await client.SendAsync(refresh);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        Assert.Equal("invalid_refresh_token", await ReadProblemCodeAsync(refreshResponse));
    }

    private static Task<HttpResponseMessage> RegisterWebAsync(HttpClient client, string email) =>
        client.PostAsJsonAsync(
            "/api/auth/web/register",
            new
            {
                email,
                password = DefaultPassword,
                firstName = "Web",
                lastName = "Patient",
                privacyConsent = true,
            });

    private static async Task<WebSession> RegisterWebSessionAsync(
        AppointMedApiFactory factory,
        string email)
    {
        using var client = factory.CreateClient();
        var response = await RegisterWebAsync(client, email);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        return new WebSession(
            body["accessToken"]!.GetValue<string>(),
            ReadCookieValues(response));
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string path,
        IReadOnlyDictionary<string, string>? cookies = null,
        string? csrfToken = null,
        string? accessToken = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (cookies is { Count: > 0 })
        {
            request.Headers.Add(
                "Cookie",
                string.Join("; ", cookies.Select(cookie => $"{cookie.Key}={cookie.Value}")));
        }

        if (csrfToken is not null)
        {
            request.Headers.Add(WebAuthDefaults.CsrfHeaderName, csrfToken);
        }

        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return request;
    }

    private static Dictionary<string, string> ReadCookieValues(HttpResponseMessage response)
    {
        var cookies = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            return cookies;
        }

        foreach (var value in values)
        {
            var pair = value.Split(';', 2)[0];
            var equals = pair.IndexOf('=');
            if (equals <= 0)
            {
                continue;
            }

            cookies[pair[..equals]] = pair[(equals + 1)..];
        }

        return cookies;
    }

    private static void AssertSessionCookieAttributes(HttpResponseMessage response, string cookieName)
    {
        var header = response.Headers
            .GetValues("Set-Cookie")
            .Single(value => value.StartsWith($"{cookieName}=", StringComparison.Ordinal));
        var lower = header.ToLowerInvariant();
        Assert.Contains("httponly", lower);
        Assert.Contains("secure", lower);
        Assert.Contains("samesite=strict", lower);
        Assert.Contains($"path={WebAuthDefaults.CookiePath}", lower);
    }

    private sealed record WebSession(
        string AccessToken,
        IReadOnlyDictionary<string, string> Cookies);
}
