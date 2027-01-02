namespace AppointMed.Api.Features.Authentication.GetCurrentUser;

public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    DateTime? PrivacyConsentAtUtc,
    DateTime? LastLoginAtUtc);
