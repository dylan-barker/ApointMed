using System.Net;
using Xunit;

namespace AppointMed.Tests.Integration;

public class ClinicTimeZoneTests : Phase4TestBase
{
    public ClinicTimeZoneTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task AuthenticatedUser_CanReadTheClinicTimeZone()
    {
        await using var context = await CreateAdminContextAsync();
        using var anonymous = context.Factory.CreateClient();

        var anonymousResponse = await anonymous.GetAsync("/api/clinic/time-zone");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);

        var response = await context.Client.GetAsync("/api/clinic/time-zone");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJsonAsync(response);
        Assert.Equal("Africa/Johannesburg", body["timeZoneId"]!.GetValue<string>());
    }
}
