namespace AppointMed.Api.Features.Authentication.RefreshToken;

public sealed class RefreshTokenRequest
{
    public string RefreshToken { get; init; } = string.Empty;
}
