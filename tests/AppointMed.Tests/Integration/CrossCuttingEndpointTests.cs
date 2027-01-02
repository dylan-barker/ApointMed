using System.Net;
using System.Text.Json.Nodes;
using Xunit;

namespace AppointMed.Tests.Integration;

public class CrossCuttingEndpointTests
{
    [Fact]
    public async Task OpenApiDocument_AndSwaggerUi_AreServedInDevelopment()
    {
        await using var factory = AppointMedApiFactory.ForEnvironment("Development");
        using var client = factory.CreateClient();

        var openApiResponse = await client.GetAsync("/openapi/v1.json");
        var swaggerResponse = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, openApiResponse.StatusCode);
        Assert.Contains("/api/samples/greeting", await openApiResponse.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, swaggerResponse.StatusCode);
    }

    [Fact]
    public async Task Cors_AllowsConfiguredOrigin()
    {
        const string origin = "https://app.appointmed.test";
        await using var factory = AppointMedApiFactory.WithConfiguration(new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = origin,
        });
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/samples/greeting?name=Thandi");
        request.Headers.Add("Origin", origin);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Cors_PreflightAllowsOnlyConfiguredMethodsAndHeaders()
    {
        const string origin = "https://app.appointmed.test";
        await using var factory = AppointMedApiFactory.WithConfiguration(new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = origin,
        });
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/auth/web/refresh");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "Content-Type, X-CSRF-Token");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
        var methods = response.Headers.GetValues("Access-Control-Allow-Methods").Single();
        Assert.Contains("POST", methods);
        Assert.DoesNotContain("PATCH", methods, StringComparison.OrdinalIgnoreCase);
        var headers = response.Headers.GetValues("Access-Control-Allow-Headers").Single();
        Assert.Contains("X-CSRF-Token", headers, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("X-Evil", headers, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Cors_RejectsUnconfiguredOrigin()
    {
        const string origin = "https://app.appointmed.test";
        await using var factory = AppointMedApiFactory.WithConfiguration(new Dictionary<string, string?>
        {
            ["Cors:AllowedOrigins:0"] = origin,
        });
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/samples/greeting?name=Thandi");
        request.Headers.Add("Origin", "https://evil.example");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task RateLimiter_ReturnsProblemDetailsWhenExceeded()
    {
        await using var factory = AppointMedApiFactory.WithConfiguration(new Dictionary<string, string?>
        {
            ["RateLimiting:PermitLimit"] = "2",
            ["RateLimiting:WindowSeconds"] = "60",
        });
        using var client = factory.CreateClient();

        var first = await client.GetAsync("/api/samples/greeting?name=Thandi");
        var second = await client.GetAsync("/api/samples/greeting?name=Thandi");
        var third = await client.GetAsync("/api/samples/greeting?name=Thandi");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Equal("application/problem+json", third.Content.Headers.ContentType?.MediaType);
        var body = JsonNode.Parse(await third.Content.ReadAsStringAsync());
        Assert.Equal("rate_limit_exceeded", body?["code"]?.GetValue<string>());
    }

    [Fact]
    public async Task SecurityHeaders_ArePresentAndSensitiveResponsesAreNotCached()
    {
        await using var factory = AppointMedApiFactory.ForEnvironment("Testing");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/privacy/export");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains(
            "frame-ancestors 'none'",
            response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task LivenessEndpoint_ReturnsHealthyWithoutDatabase()
    {
        await using var factory = AppointMedApiFactory.ForEnvironment("Testing");
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
