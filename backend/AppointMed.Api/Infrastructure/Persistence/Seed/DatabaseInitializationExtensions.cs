using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Persistence.Seed;

public static class DatabaseInitializationExtensions
{
    public static async Task MigrateDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    public static Task<bool> SeedDevelopmentDataAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default) =>
        DevelopmentDataSeeder.SeedAsync(services, cancellationToken);

    public static Task<bool> SeedInitialAdminAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default) =>
        InitialAdminSeeder.SeedAsync(services, cancellationToken);
}
