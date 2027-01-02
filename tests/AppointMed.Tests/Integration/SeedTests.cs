using System.Net;
using AppointMed.Api.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AppointMed.Tests.Integration;

public class SeedTests : DatabaseTestBase
{
    public SeedTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task InitialAdmin_IsCreatedFromConfiguration_AndSeedingIsIdempotent()
    {
        const string email = "first.admin@appointmed.test";
        const string password = "Admin#Passw0rd!";
        var configuration = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ConnectionString,
            ["InitialAdmin:Email"] = email,
            ["InitialAdmin:Password"] = password,
            ["InitialAdmin:FirstName"] = "Ada",
            ["InitialAdmin:LastName"] = "Lovelace",
        };

        await using (var factory = AppointMedApiFactory.WithConfiguration(configuration))
        {
            using var client = factory.CreateClient();
            var response = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        await using (var db = CreateContext())
        {
            var user = await db.Users.SingleAsync(candidate => candidate.Email == email);
            Assert.True(user.IsActive);
            Assert.True(user.EmailConfirmed);
            Assert.Equal("Ada", user.FirstName);
            Assert.Equal("Lovelace", user.LastName);
            Assert.False(string.IsNullOrWhiteSpace(user.PasswordHash));
            Assert.NotEqual(password, user.PasswordHash);

            var isAdministrator = await db.UserRoles
                .AnyAsync(userRole => userRole.UserId == user.Id && userRole.RoleId == SeedData.AdministratorRoleId);
            Assert.True(isAdministrator);
        }

        await using (var factory = AppointMedApiFactory.WithConfiguration(configuration))
        {
            using var client = factory.CreateClient();
            var response = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        await using (var db = CreateContext())
        {
            Assert.Equal(1, await db.Users.CountAsync(user => user.Email == email));
            Assert.Equal(1, await db.UserRoles.CountAsync(userRole => userRole.RoleId == SeedData.AdministratorRoleId));
        }
    }

    [Fact]
    public async Task DevelopmentSeeder_SeedsReferenceAndDoctorData_Idempotently()
    {
        var configuration = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = ConnectionString,
            ["Database:SeedDevelopmentData"] = "true",
            ["DevelopmentSeed:DoctorPassword"] = "Doctor#Passw0rd!",
        };

        await using (var factory = AppointMedApiFactory.WithConfiguration(configuration, "Development"))
        {
            using var client = factory.CreateClient();
            var response = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        await AssertDevelopmentSeedAsync();

        await using (var factory = AppointMedApiFactory.WithConfiguration(configuration, "Development"))
        {
            using var client = factory.CreateClient();
            var response = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        await AssertDevelopmentSeedAsync();
    }

    private async Task AssertDevelopmentSeedAsync()
    {
        await using var db = CreateContext();

        Assert.Equal(2, await db.Specialties.CountAsync());
        Assert.Equal(2, await db.ResourceTypes.CountAsync());
        Assert.Equal(3, await db.Resources.CountAsync());
        Assert.Equal(3, await db.Services.CountAsync());
        Assert.Equal(4, await db.ServiceResourceTypes.CountAsync());
        Assert.Equal(2, await db.Holidays.CountAsync());
        Assert.Equal(2, await db.Doctors.CountAsync());
        Assert.Equal(20, await db.WorkingHours.CountAsync());
        Assert.Equal(1, await db.ScheduleExceptions.CountAsync());
        Assert.Equal(1, await db.BlockedPeriods.CountAsync());

        var doctorRoleCount = await db.UserRoles.CountAsync(userRole => userRole.RoleId == SeedData.DoctorRoleId);
        Assert.Equal(2, doctorRoleCount);
        Assert.Equal(0, await db.UserRoles.CountAsync(userRole => userRole.RoleId == SeedData.AdministratorRoleId));
    }
}
