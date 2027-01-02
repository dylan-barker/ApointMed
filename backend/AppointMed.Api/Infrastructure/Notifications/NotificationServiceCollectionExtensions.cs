namespace AppointMed.Api.Infrastructure.Notifications;

public static class NotificationServiceCollectionExtensions
{
    public static IServiceCollection AddNotifications(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Host) && options.Port > 0,
                "Smtp:Host and Smtp:Port must be configured.");
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        return services;
    }
}
