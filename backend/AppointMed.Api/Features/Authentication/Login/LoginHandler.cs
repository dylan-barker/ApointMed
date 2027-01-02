using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Authentication;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace AppointMed.Api.Features.Authentication.Login;

public sealed class LoginHandler : IRequestHandler<LoginRequest, Result<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IAuthSessionService _authSessionService;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<LoginHandler> _logger;

    public LoginHandler(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        IAuthSessionService authSessionService,
        TimeProvider timeProvider,
        ILogger<LoginHandler> logger)
    {
        _userManager = userManager;
        _db = db;
        _authSessionService = authSessionService;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<AuthResponse>> HandleAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            _logger.LogWarning("Login failed: invalid credentials.");
            return Result<AuthResponse>.Failure(InvalidCredentials());
        }

        if (!user.IsActive)
        {
            _logger.LogWarning("Login failed: user {UserId} is inactive.", user.Id);
            return Result<AuthResponse>.Failure(InvalidCredentials());
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            _logger.LogWarning("Login failed: user {UserId} is locked out.", user.Id);
            return Result<AuthResponse>.Failure(
                Error.Unauthorized("account_locked", "The account is temporarily locked. Try again later."));
        }

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            if (await _userManager.IsLockedOutAsync(user))
            {
                _logger.LogWarning("User {UserId} is now locked out after repeated failed sign-in attempts.", user.Id);
            }
            else
            {
                _logger.LogWarning("Login failed: invalid credentials for user {UserId}.", user.Id);
            }

            return Result<AuthResponse>.Failure(InvalidCredentials());
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        await _db.SaveChangesAsync(cancellationToken);

        var response = await _authSessionService.IssueAsync(user, cancellationToken);
        _logger.LogInformation("User {UserId} signed in.", user.Id);
        return Result<AuthResponse>.Success(response);
    }

    private static Error InvalidCredentials() =>
        Error.Unauthorized("invalid_credentials", "The email or password is incorrect.");
}
