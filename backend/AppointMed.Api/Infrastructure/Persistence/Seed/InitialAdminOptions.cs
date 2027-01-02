namespace AppointMed.Api.Infrastructure.Persistence.Seed;

public sealed class InitialAdminOptions
{
    public const string SectionName = "InitialAdmin";

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FirstName { get; set; } = "Clinic";

    public string LastName { get; set; } = "Administrator";
}
