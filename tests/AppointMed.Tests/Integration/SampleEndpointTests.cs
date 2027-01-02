using System.Net;
using System.Text.Json.Nodes;
using AppointMed.Api.Common.Middleware;
using Xunit;

namespace AppointMed.Tests.Integration;

public class SampleEndpointTests : IClassFixture<AppointMedApiFactory>
{
    private readonly HttpClient _client;

    public SampleEndpointTests(AppointMedApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetGreeting_WithValidName_ReturnsGreeting()
    {
        var response = await _client.GetAsync("/api/samples/greeting?name=Thandi");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("Hello, Thandi!", body["message"]?.GetValue<string>());
    }

    [Fact]
    public async Task GetGreeting_WithoutName_ReturnsValidationProblem()
    {
        var response = await _client.GetAsync("/api/samples/greeting");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await ReadJsonAsync(response);
        Assert.Equal("validation_failed", body["code"]?.GetValue<string>());
        Assert.Equal("One or more validation errors occurred.", body["detail"]?.GetValue<string>());
        var errors = Assert.IsType<JsonObject>(body["errors"]);
        Assert.True(errors.ContainsKey("Name"));
    }

    [Fact]
    public async Task GetGreeting_WhenHandlerFails_ReturnsProblemWithStableCode()
    {
        var response = await _client.GetAsync("/api/samples/greeting?name=nobody");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await ReadJsonAsync(response);
        Assert.Equal("sample_not_found", body["code"]?.GetValue<string>());
        Assert.Equal("No sample record was found for that name.", body["detail"]?.GetValue<string>());
    }

    [Fact]
    public async Task CorrelationId_IsEchoedWhenValid()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/samples/greeting?name=Thandi");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, "test-correlation-123");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            "test-correlation-123",
            response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
    }

    [Fact]
    public async Task CorrelationId_IsGeneratedWhenInvalid()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/samples/greeting?name=Thandi");
        request.Headers.Add(CorrelationIdMiddleware.HeaderName, new string('x', 200));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var correlationId = response.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single();
        Assert.NotEqual(new string('x', 200), correlationId);
        Assert.InRange(correlationId.Length, 1, 64);
    }

    private static async Task<JsonNode> ReadJsonAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        return JsonNode.Parse(json) ?? throw new InvalidOperationException("Response body was empty.");
    }
}
