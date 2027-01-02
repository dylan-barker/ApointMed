using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AppointMed.Tests.Integration;

public class ResourceManagementTests : Phase4TestBase
{
    public ResourceManagementTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task ResourceTypesAndResources_CreateUpdate_ValidateAndAuthorize()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();

        var typeResponse = await admin.PostAsJsonAsync("/api/resource-types", new
        {
            name = "Room",
            description = "Consultation room",
        });
        Assert.Equal(HttpStatusCode.Created, typeResponse.StatusCode);
        var typeBody = await ReadJsonAsync(typeResponse);
        var roomTypeId = Guid.Parse(typeBody["id"]!.GetValue<string>());
        Assert.Equal("Room", typeBody["name"]!.GetValue<string>());
        Assert.True(typeBody["isActive"]!.GetValue<bool>());
        Assert.NotNull(typeBody["createdAtUtc"]);

        var duplicateType = await admin.PostAsJsonAsync("/api/resource-types", new { name = "room" });
        Assert.Equal(HttpStatusCode.Conflict, duplicateType.StatusCode);
        Assert.Equal("resource_type_already_exists", await ReadProblemCodeAsync(duplicateType));

        var invalidType = await admin.PostAsJsonAsync("/api/resource-types", new { name = "" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidType.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidType));

        var secondTypeResponse = await admin.PostAsJsonAsync("/api/resource-types", new { name = "Wheelchair" });
        Assert.Equal(HttpStatusCode.Created, secondTypeResponse.StatusCode);
        var wheelchairTypeId = Guid.Parse((await ReadJsonAsync(secondTypeResponse))["id"]!.GetValue<string>());

        var resourceResponse = await admin.PostAsJsonAsync("/api/resources", new
        {
            resourceTypeId = roomTypeId,
            name = "Room 1",
            capacity = 2,
        });
        Assert.Equal(HttpStatusCode.Created, resourceResponse.StatusCode);
        var resourceBody = await ReadJsonAsync(resourceResponse);
        var resourceId = Guid.Parse(resourceBody["id"]!.GetValue<string>());
        Assert.Equal(roomTypeId, Guid.Parse(resourceBody["resourceTypeId"]!.GetValue<string>()));
        Assert.Equal("Room", resourceBody["resourceTypeName"]!.GetValue<string>());
        Assert.Equal("Room 1", resourceBody["name"]!.GetValue<string>());
        Assert.Equal(2, resourceBody["capacity"]!.GetValue<int>());
        Assert.True(resourceBody["isActive"]!.GetValue<bool>());

        var duplicateResource = await admin.PostAsJsonAsync("/api/resources", new
        {
            resourceTypeId = roomTypeId,
            name = "room 1",
            capacity = 1,
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResource.StatusCode);
        Assert.Equal("resource_already_exists", await ReadProblemCodeAsync(duplicateResource));

        var sameNameOtherType = await admin.PostAsJsonAsync("/api/resources", new
        {
            resourceTypeId = wheelchairTypeId,
            name = "Room 1",
            capacity = 1,
        });
        Assert.Equal(HttpStatusCode.Created, sameNameOtherType.StatusCode);
        var wheelChairResourceId = Guid.Parse(
            (await ReadJsonAsync(sameNameOtherType))["id"]!.GetValue<string>());

        var invalidCapacity = await admin.PostAsJsonAsync("/api/resources", new
        {
            resourceTypeId = roomTypeId,
            name = "Bad Capacity",
            capacity = 0,
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCapacity.StatusCode);

        var unknownType = await admin.PostAsJsonAsync("/api/resources", new
        {
            resourceTypeId = Guid.NewGuid(),
            name = "Orphan Resource",
            capacity = 1,
        });
        Assert.Equal(HttpStatusCode.BadRequest, unknownType.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(unknownType));

        var patient = await RegisterSuccessAsync(anonymous, "resource.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);

        Assert.Equal(HttpStatusCode.Forbidden, (await patientClient.PostAsJsonAsync(
            "/api/resource-types",
            new { name = "Patient Type" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await patientClient.PostAsJsonAsync(
            "/api/resources",
            new { resourceTypeId = roomTypeId, name = "Patient Resource", capacity = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await patientClient.PutAsJsonAsync(
            $"/api/resources/{resourceId}",
            new { resourceTypeId = roomTypeId, name = "Patient Edit", capacity = 1, isActive = true })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await patientClient.GetAsync($"/api/resources/{resourceId}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await patientClient.GetAsync("/api/resources")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await patientClient.GetAsync("/api/resource-types")).StatusCode);

        var updateTypeResponse = await admin.PutAsJsonAsync($"/api/resource-types/{wheelchairTypeId}", new
        {
            name = "Mobility Aid",
            description = "Wheelchairs and crutches",
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, updateTypeResponse.StatusCode);
        var updatedType = await ReadJsonAsync(updateTypeResponse);
        Assert.Equal("Mobility Aid", updatedType["name"]!.GetValue<string>());
        Assert.False(updatedType["isActive"]!.GetValue<bool>());

        var conflictTypeUpdate = await admin.PutAsJsonAsync($"/api/resource-types/{roomTypeId}", new
        {
            name = "mobility aid",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Conflict, conflictTypeUpdate.StatusCode);

        var updateResourceResponse = await admin.PutAsJsonAsync($"/api/resources/{resourceId}", new
        {
            resourceTypeId = wheelchairTypeId,
            name = "Treatment Chair",
            capacity = 3,
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, updateResourceResponse.StatusCode);
        var updatedResource = await ReadJsonAsync(updateResourceResponse);
        Assert.Equal(wheelchairTypeId, Guid.Parse(updatedResource["resourceTypeId"]!.GetValue<string>()));
        Assert.Equal("Mobility Aid", updatedResource["resourceTypeName"]!.GetValue<string>());
        Assert.Equal(3, updatedResource["capacity"]!.GetValue<int>());
        Assert.False(updatedResource["isActive"]!.GetValue<bool>());

        var conflictResourceUpdate = await admin.PutAsJsonAsync($"/api/resources/{wheelChairResourceId}", new
        {
            resourceTypeId = wheelchairTypeId,
            name = "treatment chair",
            capacity = 1,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Conflict, conflictResourceUpdate.StatusCode);
        Assert.Equal("resource_already_exists", await ReadProblemCodeAsync(conflictResourceUpdate));

        var missingResource = await admin.GetAsync($"/api/resources/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingResource.StatusCode);

        var missingTypeUpdate = await admin.PutAsJsonAsync(
            $"/api/resource-types/{Guid.NewGuid()}",
            new { name = "Missing", isActive = true });
        Assert.Equal(HttpStatusCode.NotFound, missingTypeUpdate.StatusCode);

        using var unauthenticated = context.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticated.GetAsync("/api/resources")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticated.GetAsync("/api/resource-types")).StatusCode);
    }

    [Fact]
    public async Task SearchResourcesAndListResourceTypes_PaginateAndFilter()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;

        var roomTypeId = await CreateResourceTypeAsync(admin, "Room");
        var equipmentTypeId = await CreateResourceTypeAsync(admin, "Equipment");

        async Task<Guid> CreateResource(string name, Guid typeId, int capacity = 1)
        {
            var response = await admin.PostAsJsonAsync("/api/resources", new
            {
                resourceTypeId = typeId,
                name,
                capacity,
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            return Guid.Parse((await ReadJsonAsync(response))["id"]!.GetValue<string>());
        }

        var roomOneId = await CreateResource("Room One", roomTypeId);
        await CreateResource("Room Two", roomTypeId);
        await CreateResource("ECG Machine", equipmentTypeId);

        var firstPageResponse = await admin.GetAsync("/api/resources?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, firstPageResponse.StatusCode);
        var firstPage = await ReadJsonAsync(firstPageResponse);
        Assert.Equal(2, firstPage["items"]!.AsArray().Count);
        Assert.Equal(3, firstPage["totalCount"]!.GetValue<int>());
        Assert.Equal(2, firstPage["totalPages"]!.GetValue<int>());
        Assert.True(firstPage["hasNextPage"]!.GetValue<bool>());

        var secondPage = await ReadJsonAsync(await admin.GetAsync("/api/resources?page=2&pageSize=2"));
        Assert.Single(secondPage["items"]!.AsArray());
        Assert.True(secondPage["hasPreviousPage"]!.GetValue<bool>());

        var byType = await ReadJsonAsync(await admin.GetAsync($"/api/resources?resourceTypeId={roomTypeId}"));
        Assert.Equal(2, byType["totalCount"]!.GetValue<int>());

        var bySearch = await ReadJsonAsync(await admin.GetAsync("/api/resources?search=ECG"));
        Assert.Equal(1, bySearch["totalCount"]!.GetValue<int>());
        Assert.Equal("ECG Machine", bySearch["items"]![0]!["name"]!.GetValue<string>());

        Assert.Equal(
            HttpStatusCode.OK,
            (await admin.PutAsJsonAsync($"/api/resources/{roomOneId}", new
            {
                resourceTypeId = roomTypeId,
                name = "Room One",
                capacity = 1,
                isActive = false,
            })).StatusCode);
        var inactive = await ReadJsonAsync(await admin.GetAsync("/api/resources?isActive=false"));
        Assert.Equal(1, inactive["totalCount"]!.GetValue<int>());
        Assert.Equal("Room One", inactive["items"]![0]!["name"]!.GetValue<string>());

        var invalidResourcesPage = await admin.GetAsync("/api/resources?page=0&pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, invalidResourcesPage.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidResourcesPage));

        var typesPage = await ReadJsonAsync(await admin.GetAsync("/api/resource-types?page=1&pageSize=1"));
        Assert.Single(typesPage["items"]!.AsArray());
        Assert.Equal(2, typesPage["totalCount"]!.GetValue<int>());
        Assert.Equal(2, typesPage["totalPages"]!.GetValue<int>());
        Assert.True(typesPage["hasNextPage"]!.GetValue<bool>());

        var typesSearch = await ReadJsonAsync(await admin.GetAsync("/api/resource-types?search=Equip"));
        Assert.Equal(1, typesSearch["totalCount"]!.GetValue<int>());
        Assert.Equal("Equipment", typesSearch["items"]![0]!["name"]!.GetValue<string>());

        Assert.Equal(
            HttpStatusCode.OK,
            (await admin.PutAsJsonAsync($"/api/resource-types/{equipmentTypeId}", new
            {
                name = "Equipment",
                isActive = false,
            })).StatusCode);
        var inactiveTypes = await ReadJsonAsync(await admin.GetAsync("/api/resource-types?isActive=false"));
        Assert.Equal(1, inactiveTypes["totalCount"]!.GetValue<int>());

        var invalidTypesPage = await admin.GetAsync("/api/resource-types?page=0&pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, invalidTypesPage.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidTypesPage));
    }
}
