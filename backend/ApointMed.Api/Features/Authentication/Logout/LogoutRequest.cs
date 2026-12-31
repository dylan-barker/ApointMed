namespace ApointMed.Api.Features.Authentication.Logout;

public sealed class LogoutRequest
{
    public string RefreshToken { get; init; } = string.Empty;
}
