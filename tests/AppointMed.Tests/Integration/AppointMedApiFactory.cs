using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AppointMed.Tests.Integration;

public sealed class AppointMedApiFactory : WebApplicationFactory<Program>
{
    private readonly string _environment;
    private readonly IReadOnlyDictionary<string, string?> _configuration;
    private readonly Action<IServiceCollection>? _configureServices;

    public AppointMedApiFactory()
        : this("Testing", new Dictionary<string, string?>(), null)
    {
    }

    private AppointMedApiFactory(
        string environment,
        IReadOnlyDictionary<string, string?> configuration,
        Action<IServiceCollection>? configureServices)
    {
        _environment = environment;
        _configuration = configuration;
        _configureServices = configureServices;
    }

    public static AppointMedApiFactory ForEnvironment(string environment) =>
        new(environment, new Dictionary<string, string?>(), null);

    public static AppointMedApiFactory WithConfiguration(
        IReadOnlyDictionary<string, string?> configuration,
        string environment = "Testing",
        Action<IServiceCollection>? configureServices = null) =>
        new(environment, configuration, configureServices);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(_configuration);
        });

        if (_configureServices is not null)
        {
            builder.ConfigureTestServices(_configureServices);
        }
    }
}
