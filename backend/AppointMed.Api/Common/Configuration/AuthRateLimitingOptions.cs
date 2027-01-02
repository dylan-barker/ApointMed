namespace AppointMed.Api.Common.Configuration;

public sealed class AuthRateLimitingOptions
{
    public const string SectionName = "AuthRateLimiting";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}
