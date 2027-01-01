using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace ApointMed.Api.Infrastructure.Observability;

public static class ObservabilityServiceCollectionExtensions
{
    public static IServiceCollection AddObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var endpoint = configuration["Observability:OtlpEndpoint"];
        if (string.IsNullOrWhiteSpace(endpoint))
        {
            return services;
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("ApointMed.Api"))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddMeter(AppMetrics.MeterName)
                .AddOtlpExporter(options => options.Endpoint = new Uri(endpoint)));

        return services;
    }
}
