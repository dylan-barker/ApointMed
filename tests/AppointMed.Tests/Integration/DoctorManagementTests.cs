using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace AppointMed.Tests.Integration;

public class DoctorManagementTests : Phase4TestBase
{
    public DoctorManagementTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task CreateGetAndUpdateDoctor_ManagesSpecialtiesAndServices_WithValidationAndAuthorization()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();

        var specialtyOne = await CreateSpecialtyAsync(admin, "Cardiology");
        var specialtyTwo = await CreateSpecialtyAsync(admin, "Dermatology");
        var resourceTypeId = await CreateResourceTypeAsync(admin, "Consultation Room");
        var serviceId = await CreateServiceAsync(admin, "Cardiology Consultation", [resourceTypeId]);

        var practiceNumber = $"MP-{Guid.NewGuid():N}"[..18];
        var createResponse = await admin.PostAsJsonAsync("/api/doctors", new
        {
            email = "doctor.cardio@appointmed.test",
            password = DefaultPassword,
            firstName = "Naledi",
            lastName = "Mokoena",
            phoneNumber = "0823334444",
            practiceNumber,
            bio = "Cardiologist",
            capacity = 1,
            specialtyIds = new[] { specialtyOne },
            serviceIds = new[] { serviceId },
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var createdBody = await ReadJsonAsync(createResponse);
        var doctorId = Guid.Parse(createdBody["id"]!.GetValue<string>());
        Assert.Equal("doctor.cardio@appointmed.test", createdBody["email"]!.GetValue<string>());
        Assert.Equal("Naledi", createdBody["firstName"]!.GetValue<string>());
        Assert.Equal(practiceNumber, createdBody["practiceNumber"]!.GetValue<string>());
        Assert.Equal(1, createdBody["capacity"]!.GetValue<int>());
        Assert.Equal(specialtyOne, Guid.Parse(createdBody["specialties"]![0]!["id"]!.GetValue<string>()));
        Assert.Equal("Cardiology", createdBody["specialties"]![0]!["name"]!.GetValue<string>());
        Assert.Equal(serviceId, Guid.Parse(createdBody["services"]![0]!["id"]!.GetValue<string>()));
        Assert.Equal("Cardiology Consultation", createdBody["services"]![0]!["name"]!.GetValue<string>());
        Assert.Equal(30, createdBody["services"]![0]!["durationMinutes"]!.GetValue<int>());
        Assert.Equal(550m, createdBody["services"]![0]!["price"]!.GetValue<decimal>());

        var duplicateEmailResponse = await admin.PostAsJsonAsync("/api/doctors", new
        {
            email = "doctor.cardio@appointmed.test",
            password = DefaultPassword,
            firstName = "Duplicate",
            lastName = "Doctor",
            capacity = 1,
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateEmailResponse.StatusCode);
        Assert.Equal("email_already_registered", await ReadProblemCodeAsync(duplicateEmailResponse));

        var duplicatePracticeResponse = await admin.PostAsJsonAsync("/api/doctors", new
        {
            email = "doctor.duplicate.practice@appointmed.test",
            password = DefaultPassword,
            firstName = "Duplicate",
            lastName = "Practice",
            practiceNumber,
            capacity = 1,
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicatePracticeResponse.StatusCode);
        Assert.Equal("practice_number_already_exists", await ReadProblemCodeAsync(duplicatePracticeResponse));

        var invalidResponse = await admin.PostAsJsonAsync("/api/doctors", new
        {
            email = "bad-doctor-email",
            password = "weak",
            firstName = "",
            lastName = "",
            capacity = 0,
            specialtyIds = new[] { Guid.NewGuid() },
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResponse.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(invalidResponse));

        var unknownReferenceResponse = await admin.PostAsJsonAsync("/api/doctors", new
        {
            email = "doctor.unknown@appointmed.test",
            password = DefaultPassword,
            firstName = "Unknown",
            lastName = "Reference",
            capacity = 1,
            specialtyIds = new[] { Guid.NewGuid() },
        });
        Assert.Equal(HttpStatusCode.BadRequest, unknownReferenceResponse.StatusCode);
        Assert.Equal("validation_failed", await ReadProblemCodeAsync(unknownReferenceResponse));

        var patient = await RegisterSuccessAsync(anonymous, "doctor.auth.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);

        var forbiddenCreate = await patientClient.PostAsJsonAsync("/api/doctors", new
        {
            email = "forbidden.doctor@appointmed.test",
            password = DefaultPassword,
            firstName = "No",
            lastName = "Access",
            capacity = 1,
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        var forbiddenSpecialty = await patientClient.PostAsJsonAsync("/api/specialties", new { name = "Forbidden" });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenSpecialty.StatusCode);

        var patientGet = await patientClient.GetAsync($"/api/doctors/{doctorId}");
        Assert.Equal(HttpStatusCode.OK, patientGet.StatusCode);
        var patientGetBody = await ReadJsonAsync(patientGet);
        Assert.Equal("Naledi", patientGetBody["firstName"]!.GetValue<string>());

        var missingGet = await patientClient.GetAsync($"/api/doctors/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missingGet.StatusCode);

        var updateResponse = await admin.PutAsJsonAsync($"/api/doctors/{doctorId}", new
        {
            email = "doctor.cardio.updated@appointmed.test",
            firstName = "Naledi",
            lastName = "Updated",
            phoneNumber = "0825556666",
            practiceNumber,
            bio = "Updated bio",
            capacity = 2,
            isActive = true,
            specialtyIds = new[] { specialtyTwo },
            serviceIds = Array.Empty<Guid>(),
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updatedBody = await ReadJsonAsync(updateResponse);
        Assert.Equal("doctor.cardio.updated@appointmed.test", updatedBody["email"]!.GetValue<string>());
        Assert.Equal("Updated", updatedBody["lastName"]!.GetValue<string>());
        Assert.Equal(2, updatedBody["capacity"]!.GetValue<int>());
        Assert.Equal(specialtyTwo, Guid.Parse(updatedBody["specialties"]![0]!["id"]!.GetValue<string>()));
        Assert.Empty(updatedBody["services"]!.AsArray());

        var secondDoctorId = await CreateDoctorAsync(admin, "doctor.other@appointmed.test");
        var secondDoctorBody = await ReadJsonAsync(
            await admin.PostAsJsonAsync("/api/doctors", new
            {
                email = "doctor.conflict.update@appointmed.test",
                password = DefaultPassword,
                firstName = "Conflict",
                lastName = "Doctor",
                capacity = 1,
            }));
        var conflictUpdate = await admin.PutAsJsonAsync($"/api/doctors/{secondDoctorId}", new
        {
            email = "doctor.cardio.updated@appointmed.test",
            firstName = "Conflict",
            lastName = "Doctor",
            capacity = 1,
            isActive = true,
            specialtyIds = Array.Empty<Guid>(),
            serviceIds = Array.Empty<Guid>(),
        });
        Assert.Equal(HttpStatusCode.Conflict, conflictUpdate.StatusCode);
        Assert.Equal("email_already_registered", await ReadProblemCodeAsync(conflictUpdate));
        Assert.NotNull(secondDoctorBody["id"]);

        var deactivateResponse = await admin.PutAsJsonAsync($"/api/doctors/{doctorId}", new
        {
            email = "doctor.cardio.updated@appointmed.test",
            firstName = "Naledi",
            lastName = "Updated",
            capacity = 2,
            isActive = false,
            specialtyIds = new[] { specialtyTwo },
            serviceIds = Array.Empty<Guid>(),
        });
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);
        Assert.False((await ReadJsonAsync(deactivateResponse))["isActive"]!.GetValue<bool>());

        var hiddenFromPatient = await patientClient.GetAsync($"/api/doctors/{doctorId}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenFromPatient.StatusCode);
    }

    [Fact]
    public async Task SearchDoctorsAndListSpecialties_FilterPaginate_AndValidateInput()
    {
        await using var context = await CreateAdminContextAsync();
        var admin = context.Client;
        var anonymous = context.Factory.CreateClient();

        var specialtyOne = await CreateSpecialtyAsync(admin, "General Practice");
        var specialtyTwo = await CreateSpecialtyAsync(admin, "Paediatrics");
        var specialtyThree = await CreateSpecialtyAsync(admin, "Orthopaedics");
        var resourceTypeId = await CreateResourceTypeAsync(admin, "Procedure Room");
        var serviceId = await CreateServiceAsync(admin, "Minor Procedure", [resourceTypeId]);
        var otherServiceId = await CreateServiceAsync(admin, "General Consultation", [resourceTypeId]);

        for (var index = 1; index <= 3; index++)
        {
            var response = await admin.PostAsJsonAsync("/api/doctors", new
            {
                email = $"doctor.search{index}@appointmed.test",
                password = DefaultPassword,
                firstName = "Search",
                lastName = $"Doctor{index}",
                practiceNumber = $"SEARCH-{index}-{Guid.NewGuid():N}"[..20],
                capacity = 1,
                specialtyIds = index == 3 ? new[] { specialtyTwo } : new[] { specialtyOne },
                serviceIds = index == 1 ? new[] { serviceId } : new[] { otherServiceId },
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var firstPageResponse = await admin.GetAsync("/api/doctors?page=1&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, firstPageResponse.StatusCode);
        var firstPage = await ReadJsonAsync(firstPageResponse);
        Assert.Equal(2, firstPage["items"]!.AsArray().Count);
        Assert.Equal(3, firstPage["totalCount"]!.GetValue<int>());
        Assert.Equal(2, firstPage["totalPages"]!.GetValue<int>());
        Assert.True(firstPage["hasNextPage"]!.GetValue<bool>());

        var secondPageResponse = await admin.GetAsync("/api/doctors?page=2&pageSize=2");
        Assert.Equal(HttpStatusCode.OK, secondPageResponse.StatusCode);
        var secondPage = await ReadJsonAsync(secondPageResponse);
        Assert.Single(secondPage["items"]!.AsArray());
        Assert.True(secondPage["hasPreviousPage"]!.GetValue<bool>());

        var bySpecialty = await ReadJsonAsync(
            await admin.GetAsync($"/api/doctors?specialtyId={specialtyOne}"));
        Assert.Equal(2, bySpecialty["totalCount"]!.GetValue<int>());

        var byService = await ReadJsonAsync(
            await admin.GetAsync($"/api/doctors?serviceId={serviceId}"));
        Assert.Equal(1, byService["totalCount"]!.GetValue<int>());

        var bySearch = await ReadJsonAsync(
            await admin.GetAsync("/api/doctors?search=doctor.search2@appointmed.test"));
        Assert.Equal(1, bySearch["totalCount"]!.GetValue<int>());
        Assert.Equal("doctor.search2@appointmed.test", bySearch["items"]![0]!["email"]!.GetValue<string>());

        var invalidDoctorsPage = await admin.GetAsync("/api/doctors?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalidDoctorsPage.StatusCode);

        var specialtiesPage = await ReadJsonAsync(
            await admin.GetAsync("/api/specialties?page=1&pageSize=2"));
        Assert.Equal(2, specialtiesPage["items"]!.AsArray().Count);
        Assert.Equal(3, specialtiesPage["totalCount"]!.GetValue<int>());

        var filteredSpecialties = await ReadJsonAsync(
            await admin.GetAsync("/api/specialties?search=Paediatr"));
        Assert.Equal(1, filteredSpecialties["totalCount"]!.GetValue<int>());
        Assert.Equal("Paediatrics", filteredSpecialties["items"]![0]!["name"]!.GetValue<string>());

        var duplicateSpecialty = await admin.PostAsJsonAsync("/api/specialties", new { name = "paediatrics" });
        Assert.Equal(HttpStatusCode.Conflict, duplicateSpecialty.StatusCode);
        Assert.Equal("specialty_already_exists", await ReadProblemCodeAsync(duplicateSpecialty));

        var updateSpecialtyResponse = await admin.PutAsJsonAsync($"/api/specialties/{specialtyThree}", new
        {
            name = "Orthopaedic Surgery",
            description = "Bones",
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, updateSpecialtyResponse.StatusCode);
        Assert.False((await ReadJsonAsync(updateSpecialtyResponse))["isActive"]!.GetValue<bool>());

        var inactiveSpecialties = await ReadJsonAsync(
            await admin.GetAsync("/api/specialties?isActive=false"));
        Assert.Equal(1, inactiveSpecialties["totalCount"]!.GetValue<int>());

        var invalidSpecialtiesPage = await admin.GetAsync("/api/specialties?page=0&pageSize=500");
        Assert.Equal(HttpStatusCode.BadRequest, invalidSpecialtiesPage.StatusCode);

        var patient = await RegisterSuccessAsync(anonymous, "doctor.list.patient@appointmed.test");
        using var patientClient = CreateClientWithToken(context.Factory, patient.AccessToken);
        Assert.Equal(HttpStatusCode.OK, (await patientClient.GetAsync("/api/doctors")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await patientClient.GetAsync("/api/specialties")).StatusCode);
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (await patientClient.PutAsJsonAsync($"/api/specialties/{specialtyThree}", new
            {
                name = "Not Allowed",
                isActive = true,
            })).StatusCode);

        using var unauthenticated = context.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await unauthenticated.GetAsync("/api/doctors")).StatusCode);
    }
}
