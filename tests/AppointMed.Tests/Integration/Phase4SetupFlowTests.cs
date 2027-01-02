using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AppointMed.Tests.Integration;

public class Phase4SetupFlowTests : Phase4TestBase
{
    public Phase4SetupFlowTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Administrator_CanSetUpDoctorOfferingServiceThatNeedsARoom()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;

        var roomTypeId = await CreateResourceTypeAsync(admin, "Room");
        var roomResponse = await admin.PostAsJsonAsync("/api/resources", new
        {
            resourceTypeId = roomTypeId,
            name = "Consultation Room 1",
            capacity = 1,
        });
        Assert.Equal(HttpStatusCode.Created, roomResponse.StatusCode);
        var roomBody = await ReadJsonAsync(roomResponse);
        var roomId = Guid.Parse(roomBody["id"]!.GetValue<string>());

        var specialtyId = await CreateSpecialtyAsync(admin, "General Practice");
        var serviceId = await CreateServiceAsync(
            admin,
            "Standard Consultation",
            [roomTypeId],
            []);
        var doctorId = await CreateDoctorAsync(
            admin,
            "doctor.setup@appointmed.test",
            [specialtyId],
            [serviceId]);

        var doctorResponse = await admin.GetAsync($"/api/doctors/{doctorId}");
        Assert.Equal(HttpStatusCode.OK, doctorResponse.StatusCode);
        var doctor = await ReadJsonAsync(doctorResponse);
        Assert.Equal("General Practice", doctor["specialties"]![0]!["name"]!.GetValue<string>());
        Assert.Equal("Standard Consultation", doctor["services"]![0]!["name"]!.GetValue<string>());

        var serviceResponse = await admin.GetAsync($"/api/services/{serviceId}");
        Assert.Equal(HttpStatusCode.OK, serviceResponse.StatusCode);
        var service = await ReadJsonAsync(serviceResponse);
        Assert.Equal(30, service["durationMinutes"]!.GetValue<int>());
        Assert.Equal(550m, service["price"]!.GetValue<decimal>());
        Assert.Equal(roomTypeId, Guid.Parse(service["requiredResourceTypes"]![0]!["id"]!.GetValue<string>()));
        Assert.Equal("Room", service["requiredResourceTypes"]![0]!["name"]!.GetValue<string>());
        Assert.Equal(doctorId, Guid.Parse(service["doctors"]![0]!["id"]!.GetValue<string>()));

        var resourceResponse = await admin.GetAsync($"/api/resources/{roomId}");
        Assert.Equal(HttpStatusCode.OK, resourceResponse.StatusCode);
        var resource = await ReadJsonAsync(resourceResponse);
        Assert.Equal("Consultation Room 1", resource["name"]!.GetValue<string>());
        Assert.Equal(roomTypeId, Guid.Parse(resource["resourceTypeId"]!.GetValue<string>()));
        Assert.Equal(1, resource["capacity"]!.GetValue<int>());

        var anonymous = context.Factory.CreateClient();
        var patient = await RegisterSuccessAsync(anonymous, "setup.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);
        var patientDoctor = await ReadJsonAsync(await patientClient.GetAsync($"/api/doctors/{doctorId}"));
        Assert.Equal("Standard Consultation", patientDoctor["services"]![0]!["name"]!.GetValue<string>());
    }
}
