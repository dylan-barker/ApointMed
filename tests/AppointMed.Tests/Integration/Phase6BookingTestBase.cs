using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace AppointMed.Tests.Integration;

public abstract class Phase6BookingTestBase : Phase4TestBase
{
    protected Phase6BookingTestBase(PostgresFixture postgres)
        : base(postgres)
    {
    }

    protected static async Task<Guid> CreateWorkingHoursAsync(
        HttpClient admin,
        Guid doctorId,
        string dayOfWeek,
        string startTime,
        string endTime)
    {
        var response = await admin.PostAsJsonAsync(
            $"/api/doctors/{doctorId}/working-hours",
            new { dayOfWeek, startTime, endTime });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Guid.Parse((await ReadJsonAsync(response))["id"]!.GetValue<string>());
    }

    protected static Task<HttpResponseMessage> CreateBookingAsync(
        HttpClient client,
        Guid doctorId,
        Guid serviceId,
        DateTime startDateTimeUtc,
        Guid? customerId,
        string idempotencyKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings")
        {
            Content = JsonContent.Create(new
            {
                customerId,
                doctorId,
                serviceId,
                startDateTimeUtc,
            }),
        };
        request.Headers.Add("Idempotency-Key", idempotencyKey);
        return client.SendAsync(request);
    }

    protected static string NewIdempotencyKey() => Guid.NewGuid().ToString("N");

    protected static DateOnly FindFutureMonday()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var daysUntilMonday = ((int)DayOfWeek.Monday - (int)today.DayOfWeek + 7) % 7;
        if (daysUntilMonday < 10)
        {
            daysUntilMonday += 7;
        }

        return today.AddDays(daysUntilMonday);
    }

    protected static DateTime LocalToUtc(DateOnly date, int localHour, int localMinute = 0) =>
        DateTime.SpecifyKind(
            new DateTime(date.Year, date.Month, date.Day, localHour, localMinute, 0, DateTimeKind.Utc)
                .AddHours(-2),
            DateTimeKind.Utc);

    protected static string FormatDate(DateOnly date) =>
        date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    protected static string CreateAccessToken(Guid userId, string role, params string[] permissions)
    {
        var claims = new List<Claim>
        {
            new("sub", userId.ToString()),
            new("role", role),
        };
        claims.AddRange(permissions.Select(permission => new Claim("permission", permission)));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: JwtIssuer,
            audience: JwtAudience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-5),
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    protected static async Task<Guid> ReadCreatedBookingIdAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Guid.Parse((await ReadJsonAsync(response))["id"]!.GetValue<string>());
    }

}
