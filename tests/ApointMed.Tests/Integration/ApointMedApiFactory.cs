using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace ApointMed.Tests.Integration;

public sealed class ApointMedApiFactory : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly IReadOnlyDictionary<string, string?> _configuration;

    public ApointMedApiFactory()
        : this("Testing", new Dictionary<string, string?>())
    {
    }

    private ApointMedApiFactory(string environment, IReadOnlyDictionary<string, string?> configuration)
    {
        _environment = environment;
        _configuration = configuration;
    }

    public static ApointMedApiFactory ForEnvironment(string environment) =>
        new(environment, new Dictionary<string, string?>());

    public static ApointMedApiFactory WithConfiguration(
        IReadOnlyDictionary<string, string?> configuration,
        string environment = "Testing") =>
        new(environment, configuration);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(_configuration);
        });
    }
}
