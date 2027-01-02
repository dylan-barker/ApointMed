using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AppointMed.Tests.Integration;

public class ServiceManagementTests : Phase4TestBase
{
    public ServiceManagementTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task ServiceLifecycle_ManagesDurationPriceResourceTypesAndDoctors_WithValidationAndAuthorization()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();

        var roomTypeId = await CreateResourceTypeAsync(admin, "Room");
        var equipmentTypeId = await CreateResourceTypeAsync(admin, "Ultrasound Machine");
        var specialtyId = await CreateSpecialtyAsync(admin, "Obstetrics");
        var doctorId = await CreateDoctorAsync(admin, "doctor.service@appointmed.test", [specialtyId]);

        var createResponse = await admin.PostAsJsonAsync("/api/services", new
        {
            name = "Ultrasound Scan",
            description = "Obstetric ultrasound",
            durationMinutes = 30,
            price = 550m,
            requiredResourceTypeIds = new[] { roomTypeId, equipmentTypeId },
            doctorIds = new[] { doctorId },
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var body = await ReadJsonAsync(createResponse);
        var serviceId = Guid.Parse(body["id"]!.GetValue<string>());
        Assert.Equal("Ultrasound Scan", body["name"]!.GetValue<string>());
        Assert.Equal(30, body["durationMinutes"]!.GetValue<int>());
        Assert.Equal(550m, body["price"]!.GetValue<decimal>());
        Assert.True(body["isActive"]!.GetValue<bool>());
        Assert.Equal(2, body["requiredResourceTypes"]!.AsArray().Count);
        Assert.Contains(
            body["requiredResourceTypes"]!.AsArray(),
            node => Guid.Parse(node!["id"]!.GetValue<string>()) == roomTypeId && node["name"]!.GetValue<string>() == "Room");
        Assert.Equal(doctorId, Guid.Parse(body["doctors"]![0]!["id"]!.GetValue<string>()));
        Assert.Equal("Doctor", body["doctors"]![0]!["firstName"]!.GetValue<string>());

        var duplicateResponse = await admin.PostAsJsonAsync("/api/services", new
        {
            name = "ultrasound scan",
            durationMinutes = 20,
            price = 100m,
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        Assert.Equal("service_already_exists", await ReadProblemCodeAsync(duplicateResponse));

        var invalidResponse = await admin.PostAsJsonAsync("/api/services", new
        {
            name = "",
            durationMinutes = 0,
            price = -10m,
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidResponse));

        var unknownResourceTypeResponse = await admin.PostAsJsonAsync("/api/services", new
        {
            name = "Unknown Resource Type",
            durationMinutes = 15,
            price = 100m,
            requiredResourceTypeIds = new[] { Guid.NewGuid() },
        });
        Assert.Equal(HttpStatusCode.BadRequest, unknownResourceTypeResponse.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(unknownResourceTypeResponse));

        var unknownDoctorResponse = await admin.PostAsJsonAsync("/api/services", new
        {
            name = "Unknown Doctor",
            durationMinutes = 15,
            price = 100m,
            doctorIds = new[] { Guid.NewGuid() },
        });
        Assert.Equal(HttpStatusCode.BadRequest, unknownDoctorResponse.StatusCode);

        var patient = await RegisterSuccessAsync(anonymous, "service.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);

        var patientGetResponse = await patientClient.GetAsync($"/api/services/{serviceId}");
        Assert.Equal(HttpStatusCode.OK, patientGetResponse.StatusCode);
        Assert.Equal("Ultrasound Scan", (await ReadJsonAsync(patientGetResponse))["name"]!.GetValue<string>());

        var forbiddenCreate = await patientClient.PostAsJsonAsync("/api/services", new
        {
            name = "Patient Service",
            durationMinutes = 15,
            price = 100m,
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.PutAsJsonAsync($"/api/services/{serviceId}", new
            {
                name = "Patient Edit",
                durationMinutes = 15,
                price = 100m,
                isActive = true,
            })).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.DeleteAsync($"/api/services/{serviceId}")).StatusCode);

        var updateResponse = await admin.PutAsJsonAsync($"/api/services/{serviceId}", new
        {
            name = "Ultrasound Scan",
            description = "Updated",
            durationMinutes = 45,
            price = 700m,
            isActive = true,
            requiredResourceTypeIds = new[] { equipmentTypeId },
            doctorIds = Array.Empty<Guid>(),
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedBody = await ReadJsonAsync(updateResponse);
        Assert.Equal(45, updatedBody["durationMinutes"]!.GetValue<int>());
        Assert.Equal(700m, updatedBody["price"]!.GetValue<decimal>());
        Assert.Equal(equipmentTypeId, Guid.Parse(updatedBody["requiredResourceTypes"]![0]!["id"]!.GetValue<string>()));
        Assert.Single(updatedBody["requiredResourceTypes"]!.AsArray());
        Assert.Empty(updatedBody["doctors"]!.AsArray());

        var relinkResponse = await admin.PutAsJsonAsync($"/api/services/{serviceId}", new
        {
            name = "Ultrasound Scan",
            description = "Updated",
            durationMinutes = 45,
            price = 700m,
            isActive = true,
            requiredResourceTypeIds = new[] { roomTypeId, equipmentTypeId },
            doctorIds = new[] { doctorId },
        });
        Assert.Equal(HttpStatusCode.OK, relinkResponse.StatusCode);
        var relinkedBody = await ReadJsonAsync(relinkResponse);
        Assert.Equal(2, relinkedBody["requiredResourceTypes"]!.AsArray().Count);
        Assert.Equal(doctorId, Guid.Parse(relinkedBody["doctors"]![0]!["id"]!.GetValue<string>()));

        var secondServiceResponse = await admin.PostAsJsonAsync("/api/services", new
        {
            name = "Second Service",
            durationMinutes = 20,
            price = 250m,
        });
        Assert.Equal(HttpStatusCode.Created, secondServiceResponse.StatusCode);
        var conflictUpdate = await admin.PutAsJsonAsync($"/api/services/{serviceId}", new
        {
            name = "second service",
            durationMinutes = 45,
            price = 700m,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Conflict, conflictUpdate.StatusCode);
        Assert.Equal("service_already_exists", await ReadProblemCodeAsync(conflictUpdate));

        var deactivateResponse = await admin.DeleteAsync($"/api/services/{serviceId}");
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        Assert.False((await ReadJsonAsync(deactivateResponse))["isActive"]!.GetValue<bool>());

        var getDeactivated = await ReadJsonAsync(await admin.GetAsync($"/api/services/{serviceId}"));
        Assert.False(getDeactivated["isActive"]!.GetValue<bool>());

        var missingGet = await admin.GetAsync($"/api/services/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingGet.StatusCode);

        using var unauthenticated = context.Factory.CreateClient();
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await unauthenticated.GetAsync($"/api/services/{serviceId}")).StatusCode);
    }

    [Fact]
    public async Task SearchServices_FiltersAndPaginates()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;

        var roomTypeId = await CreateResourceTypeAsync(admin, "Room");
        var labTypeId = await CreateResourceTypeAsync(admin, "Laboratory");
        var doctorOneId = await CreateDoctorAsync(admin, "doctor.service.one@appointmed.test");
        var doctorTwoId = await CreateDoctorAsync(admin, "doctor.service.two@appointmed.test");

        var alphaId = await CreateServiceAsync(admin, "Alpha Consultation", [roomTypeId], [doctorOneId]);
        var betaId = await CreateServiceAsync(admin, "Beta Blood Test", [labTypeId], [doctorTwoId]);
        await CreateServiceAsync(admin, "Gamma Follow-up", [roomTypeId], [doctorOneId]);
        Assert.NotEqual(alphaId, betaId);

        var firstPageResponse = await admin.GetAsync("/api/services?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, firstPageResponse.StatusCode);
        var firstPage = await ReadJsonAsync(firstPageResponse);
        Assert.Equal(2, firstPage["items"]!.AsArray().Count);
        Assert.Equal(3, firstPage["totalCount"]!.GetValue<int>());
        Assert.Equal(2, firstPage["totalPages"]!.GetValue<int>());
        Assert.True(firstPage["hasNextPage"]!.GetValue<bool>());

        var secondPage = await ReadJsonAsync(await admin.GetAsync("/api/services?page=2&pageSize=2"));
        Assert.Single(secondPage["items"]!.AsArray());
        Assert.True(secondPage["hasPreviousPage"]!.GetValue<bool>());

        var byDoctor = await ReadJsonAsync(await admin.GetAsync($"/api/services?doctorId={doctorOneId}"));
        Assert.Equal(2, byDoctor["totalCount"]!.GetValue<int>());

        var byResourceType = await ReadJsonAsync(await admin.GetAsync($"/api/services?resourceTypeId={labTypeId}"));
        Assert.Equal(1, byResourceType["totalCount"]!.GetValue<int>());
        Assert.Equal("Beta Blood Test", byResourceType["items"]![0]!["name"]!.GetValue<string>());

        var bySearch = await ReadJsonAsync(await admin.GetAsync("/api/services?search=Gamma"));
        Assert.Equal(1, bySearch["totalCount"]!.GetValue<int>());
        Assert.Equal("Gamma Follow-up", bySearch["items"]![0]!["name"]!.GetValue<string>());

        Assert.Equal(HttpStatusCode.OK, (await admin.DeleteAsync($"/api/services/{betaId}")).StatusCode);
        var inactive = await ReadJsonAsync(await admin.GetAsync("/api/services?isActive=false"));
        Assert.Equal(1, inactive["totalCount"]!.GetValue<int>());
        Assert.Equal("Beta Blood Test", inactive["items"]![0]!["name"]!.GetValue<string>());

        var active = await ReadJsonAsync(await admin.GetAsync("/api/services?isActive=true"));
        Assert.Equal(2, active["totalCount"]!.GetValue<int>());

        var invalidPage = await admin.GetAsync("/api/services?page=0&pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidPage));

        using var unauthenticated = context.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticated.GetAsync("/api/services")).StatusCode);
    }
}
