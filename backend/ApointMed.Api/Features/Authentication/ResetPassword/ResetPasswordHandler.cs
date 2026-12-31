using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Infrastructure.Authentication;
using ApointMed.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace ApointMed.Api.Features.Authentication.ResetPassword;

public sealed class ResetPasswordHandler : IRequestHandler<ResetPasswordRequest, Result>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthSessionService _authSessionService;
    private readonly ILogger<ResetPasswordHandler> _logger;

    public ResetPasswordHandler(
        UserManager<ApplicationUser> userManager,
        IAuthSessionService authSessionService,
        ILogger<ResetPasswordHandler> logger)
    {
        _userManager = userManager;
        _authSessionService = authSessionService;
        _logger = logger;
    }

    public async Task<Result> HandleAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.IsActive)
        {
            return Result.Failure(InvalidResetToken());
        }

        var resetResult = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!resetResult.Succeeded)
        {
            if (resetResult.Errors.Any(error => error.Code == "InvalidToken"))
            {
                return Result.Failure(InvalidResetToken());
            }

            var errors = resetResult.Errors
                .GroupBy(error => error.Code.StartsWith("Password", StringComparison.Ordinal) ? "newPassword" : "request")
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.Description).Distinct().ToArray());

            return Result.Failure(Error.Validation(
                ValidationErrorCodes.ValidationFailed,
                "One or more validation errors occurred.",
                errors));
        }

        await _userManager.SetLockoutEndDateAsync(user, null);
        await _userManager.ResetAccessFailedCountAsync(user);
        await _authSessionService.RevokeAllSessionsAsync(user.Id, cancellationToken);

        _logger.LogInformation("Password was reset for user {UserId}; all refresh token families were revoked.", user.Id);
        return Result.Success();
    }

    private static Error InvalidResetToken() =>
        Error.Validation("invalid_reset_token", "The password reset token is invalid or has expired.");
}
