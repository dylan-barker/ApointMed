using System.Net;
using System.Text.Json.Nodes;
using Xunit;

namespace ApointMed.Tests.Integration;

public class CrossCuttingEndpointTests
{
    [Fact]
    public async Task OpenApiDocument_AndSwaggerUi_AreServedInDevelopment()
    {
        await using var factory = ApointMedApiFactory.ForEnvironment("Development");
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
        const string origin = "https://app.apointmed.test";
        await using var factory = ApointMedApiFactory.WithConfiguration(new Dictionary<string, string?>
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
    public async Task RateLimiter_ReturnsProblemDetailsWhenExceeded()
    {
        await using var factory = ApointMedApiFactory.WithConfiguration(new Dictionary<string, string?>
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
}
