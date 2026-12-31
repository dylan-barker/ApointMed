namespace ApointMed.Api.Infrastructure.Authentication;

public sealed class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public int TokenLifetimeMinutes { get; set; } = 60;

    public string ResetLink { get; set; } = "apointmed://reset-password";
}
