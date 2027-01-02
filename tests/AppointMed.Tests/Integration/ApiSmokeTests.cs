using System.Net;
using Xunit;

namespace AppointMed.Tests.Integration;

public class ApiSmokeTests : IClassFixture<AppointMedApiFactory>
{
    private readonly HttpClient _client;

    public ApiSmokeTests(AppointMedApiFactory factory)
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
