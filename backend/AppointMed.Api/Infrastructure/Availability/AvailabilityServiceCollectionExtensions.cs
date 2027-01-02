namespace AppointMed.Api.Infrastructure.Availability;

public static class AvailabilityServiceCollectionExtensions
{
    public static IServiceCollection AddAvailability(this IServiceCollection services)
    {
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IScheduleConflictService, ScheduleConflictService>();
        return services;
    }
}
