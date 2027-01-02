namespace AppointMed.Api.Common.Authorization;

public static class AuthorizationPolicies
{
    public const string AuthenticatedUser = "authenticated-user";
    public const string Patient = "patient";
    public const string Doctor = "doctor";
    public const string Administrator = "administrator";

    public static string Permission(string permission) => $"permission:{permission}";
}

public static class RateLimitingPolicies
{
    public const string Authentication = "authentication";
}
