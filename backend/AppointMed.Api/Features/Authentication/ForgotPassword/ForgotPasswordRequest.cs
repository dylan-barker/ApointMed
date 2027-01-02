namespace AppointMed.Api.Features.Authentication.ForgotPassword;

public sealed class ForgotPasswordRequest
{
    public string Email { get; init; } = string.Empty;
}
