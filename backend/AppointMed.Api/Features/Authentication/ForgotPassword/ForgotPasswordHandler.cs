using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Authentication;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Notifications;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace AppointMed.Api.Features.Authentication.ForgotPassword;

public sealed class ForgotPasswordHandler : IRequestHandler<ForgotPasswordRequest, Result>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmailSender _emailSender;
    private readonly PasswordResetOptions _options;
    private readonly ILogger<ForgotPasswordHandler> _logger;

    public ForgotPasswordHandler(
        UserManager<ApplicationUser> userManager,
        IEmailSender emailSender,
        IOptions<PasswordResetOptions> options,
        ILogger<ForgotPasswordHandler> logger)
    {
        _userManager = userManager;
        _emailSender = emailSender;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            return Result.Success();
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = BuildResetLink(user.Email ?? request.Email.Trim(), token);

        var message = new EmailMessage(
            user.Email ?? request.Email.Trim(),
            "Reset your AppointMed password",
            $"Use this link to reset your password: {link}\n\n" +
            $"The link expires in {_options.TokenLifetimeMinutes} minutes. If you did not request a password reset, you can ignore this email.",
            $"<p>Use this link to reset your password: <a href=\"{link}\">Reset password</a></p>" +
            $"<p>The link expires in {_options.TokenLifetimeMinutes} minutes. If you did not request a password reset, you can ignore this email.</p>");

        try
        {
            await _emailSender.SendAsync(message, cancellationToken);
            _logger.LogInformation("Password reset email sent for user {UserId}.", user.Id);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Password reset email could not be sent for user {UserId}.", user.Id);
        }

        return Result.Success();
    }

    private string BuildResetLink(string email, string token)
    {
        var separator = _options.ResetLink.Contains('?', StringComparison.Ordinal) ? '&' : '?';
        return $"{_options.ResetLink}{separator}email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }
}
