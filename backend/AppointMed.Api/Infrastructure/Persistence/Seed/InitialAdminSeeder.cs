using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace AppointMed.Api.Infrastructure.Persistence.Seed;

public static class InitialAdminSeeder
{
    public static async Task<bool> SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var options = provider.GetRequiredService<IOptions<InitialAdminOptions>>().Value;

        var email = options.Email.Trim();
        var password = options.Password;
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "InitialAdmin:Email and InitialAdmin:Password must both be configured to create the first administrator.");
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(InitialAdminSeeder));
        var roleName = Role.Administrator.ToString();
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = options.FirstName.Trim(),
                LastName = options.LastName.Trim(),
                IsActive = true,
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "The initial administrator could not be created: " +
                    string.Join("; ", createResult.Errors.Select(error => $"{error.Code}: {error.Description}")));
            }

            logger.LogInformation("Initial administrator account created for {Email}.", email);
        }

        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "The initial administrator role could not be assigned: " +
                    string.Join("; ", roleResult.Errors.Select(error => $"{error.Code}: {error.Description}")));
            }
        }

        return true;
    }
}
