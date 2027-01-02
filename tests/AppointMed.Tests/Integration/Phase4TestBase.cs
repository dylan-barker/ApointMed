using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace AppointMed.Tests.Integration;

public abstract class Phase4TestBase : AuthenticationTestBase
{
    protected const string AdminEmail = "phase4.admin@appointmed.test";
    protected const string AdminPassword = "Admin#Passw0rd!";

    protected Phase4TestBase(PostgresFixture postgres)
        : base(postgres)
    {
    }

    protected async Task<AdminContext> CreateAdminContextAsync()
    {
        var factory = CreateFactory(new Dictionary<string, string?>
        {
            ["InitialAdmin:Email"] = AdminEmail,
            ["InitialAdmin:Password"] = AdminPassword,
            ["InitialAdmin:FirstName"] = "Ada",
            ["InitialAdmin:LastName"] = "Lovelace",
            ["RateLimiting:PermitLimit"] = "5000",
            ["AuthRateLimiting:PermitLimit"] = "5000",
        });

        var client = factory.CreateClient();
        var admin = await LoginSuccessAsync(client, AdminEmail, AdminPassword);
        UseToken(client, admin.AccessToken);
        return new AdminContext(factory, client, admin);
    }

    protected HttpClient CreateClientWithToken(AppointMedApiFactory factory, string accessToken)
    {
        var client = factory.CreateClient();
        UseToken(client, accessToken);
        return client;
    }

    protected static void UseToken(HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    protected static async Task<Guid> CreateResourceTypeAsync(HttpClient adminClient, string name)
    {
        var response = await adminClient.PostAsJsonAsync("/api/resource-types", new { name, description = "Test" });
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        return Guid.Parse(body["id"]!.GetValue<string>());
    }

    protected static async Task<Guid> CreateSpecialtyAsync(HttpClient adminClient, string name)
    {
        var response = await adminClient.PostAsJsonAsync("/api/specialties", new { name, description = "Test" });
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        return Guid.Parse(body["id"]!.GetValue<string>());
    }

    protected static async Task<Guid> CreateDoctorAsync(
        HttpClient adminClient,
        string email,
        IReadOnlyList<Guid>? specialtyIds = null,
        IReadOnlyList<Guid>? serviceIds = null)
    {
        var response = await adminClient.PostAsJsonAsync("/api/doctors", new
        {
            email,
            password = DefaultPassword,
            firstName = "Doctor",
            lastName = "One",
            practiceNumber = $"PR-{Guid.NewGuid():N}"[..20],
            capacity = 1,
            specialtyIds = specialtyIds ?? [],
            serviceIds = serviceIds ?? [],
        });
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        return Guid.Parse(body["id"]!.GetValue<string>());
    }

    protected static async Task<Guid> CreateServiceAsync(
        HttpClient adminClient,
        string name,
        IReadOnlyList<Guid>? resourceTypeIds = null,
        IReadOnlyList<Guid>? doctorIds = null)
    {
        var response = await adminClient.PostAsJsonAsync("/api/services", new
        {
            name,
            description = "Consultation",
            durationMinutes = 30,
            price = 550m,
            requiredResourceTypeIds = resourceTypeIds ?? [],
            doctorIds = doctorIds ?? [],
        });
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJsonAsync(response);
        return Guid.Parse(body["id"]!.GetValue<string>());
    }
}

public sealed class AdminContext : IAsyncDisposable
{
    public AdminContext(AppointMedApiFactory factory, HttpClient client, AuthTokens tokens)
    {
        Factory = factory;
        Client = client;
        Tokens = tokens;
    }

    public AppointMedApiFactory Factory { get; }

    public HttpClient Client { get; }

    public AuthTokens Tokens { get; }

    public ValueTask DisposeAsync()
    {
        Client.Dispose();
        return Factory.DisposeAsync();
    }
}
