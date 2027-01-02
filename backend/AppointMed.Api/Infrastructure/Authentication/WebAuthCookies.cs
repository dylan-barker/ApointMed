using System.Security.Cryptography;
using System.Text;
using AppointMed.Api.Common.Results;
using Microsoft.Extensions.Options;

namespace AppointMed.Api.Infrastructure.Authentication;

public static class WebAuthDefaults
{
    public const string RefreshCookieName = "appointmed_refresh";
    public const string CsrfCookieName = "appointmed_csrf";
    public const string CsrfHeaderName = "X-CSRF-Token";
    public const string CookiePath = "/api/auth/web";
}

public static class WebAuthErrors
{
    public static Error Csrf => Error.Forbidden(
        "csrf_validation_failed",
        "The CSRF token is missing or invalid.");

    public static Error InvalidRefreshToken => Error.Unauthorized(
        "invalid_refresh_token",
        "The refresh token is invalid or has expired.");
}

public interface IWebAuthCookies
{
    string? ReadRefreshToken(HttpRequest request);

    bool ValidateCsrf(HttpRequest request);

    void IssueSessionCookies(HttpResponse response, string refreshToken, DateTime refreshExpiresAtUtc);

    void RotateRefreshCookie(HttpResponse response, string refreshToken, DateTime refreshExpiresAtUtc);

    string EnsureCsrfToken(HttpRequest request, HttpResponse response);

    void ClearSessionCookies(HttpResponse response);
}

public sealed class WebAuthCookies : IWebAuthCookies
{
    private const int TokenByteLength = 32;

    private readonly JwtOptions _options;
    private readonly TimeProvider _timeProvider;

    public WebAuthCookies(IOptions<JwtOptions> options, TimeProvider timeProvider)
    {
        _options = options.Value;
        _timeProvider = timeProvider;
    }

    public string? ReadRefreshToken(HttpRequest request) =>
        request.Cookies.TryGetValue(WebAuthDefaults.RefreshCookieName, out var token) &&
        !string.IsNullOrWhiteSpace(token)
            ? token
            : null;

    public bool ValidateCsrf(HttpRequest request)
    {
        var cookieToken = request.Cookies[WebAuthDefaults.CsrfCookieName];
        var headerToken = request.Headers[WebAuthDefaults.CsrfHeaderName].ToString();
        if (string.IsNullOrWhiteSpace(cookieToken) || string.IsNullOrWhiteSpace(headerToken))
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(cookieToken),
            Encoding.UTF8.GetBytes(headerToken));
    }

    public void IssueSessionCookies(
        HttpResponse response,
        string refreshToken,
        DateTime refreshExpiresAtUtc)
    {
        AppendRefreshCookie(response, refreshToken, refreshExpiresAtUtc);
        AppendCsrfCookie(response, GenerateToken(), refreshExpiresAtUtc);
    }

    public void RotateRefreshCookie(
        HttpResponse response,
        string refreshToken,
        DateTime refreshExpiresAtUtc) =>
        AppendRefreshCookie(response, refreshToken, refreshExpiresAtUtc);

    public string EnsureCsrfToken(HttpRequest request, HttpResponse response)
    {
        if (request.Cookies.TryGetValue(WebAuthDefaults.CsrfCookieName, out var existing) &&
            !string.IsNullOrWhiteSpace(existing))
        {
            return existing;
        }

        var token = GenerateToken();
        AppendCsrfCookie(
            response,
            token,
            _timeProvider.GetUtcNow().UtcDateTime.AddDays(_options.RefreshTokenDays));
        return token;
    }

    public void ClearSessionCookies(HttpResponse response)
    {
        response.Cookies.Delete(WebAuthDefaults.RefreshCookieName, DeleteCookieOptions());
        response.Cookies.Delete(WebAuthDefaults.CsrfCookieName, DeleteCookieOptions());
    }

    private static void AppendRefreshCookie(
        HttpResponse response,
        string token,
        DateTime expiresAtUtc) =>
        response.Cookies.Append(
            WebAuthDefaults.RefreshCookieName,
            token,
            SessionCookieOptions(expiresAtUtc));

    private static void AppendCsrfCookie(
        HttpResponse response,
        string token,
        DateTime expiresAtUtc) =>
        response.Cookies.Append(
            WebAuthDefaults.CsrfCookieName,
            token,
            SessionCookieOptions(expiresAtUtc));

    private static CookieOptions SessionCookieOptions(DateTime expiresAtUtc) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = WebAuthDefaults.CookiePath,
        Expires = Utc(expiresAtUtc),
        IsEssential = true,
    };

    private static CookieOptions DeleteCookieOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = WebAuthDefaults.CookiePath,
        IsEssential = true,
    };

    private static DateTimeOffset Utc(DateTime value) =>
        new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static string GenerateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(TokenByteLength))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
}
