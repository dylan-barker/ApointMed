using System.Net;
using Xunit;

namespace ApointMed.Tests.Integration;

public class ApiSmokeTests : IClassFixture<ApointMedApiFactory>
{
    private readonly HttpClient _client;

    public ApiSmokeTests(ApointMedApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
