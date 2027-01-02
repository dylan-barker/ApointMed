using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Authentication;

namespace AppointMed.Api.Features.Authentication.Logout;

public sealed class LogoutHandler : IRequestHandler<LogoutRequest, Result>
{
    private readonly IAuthSessionService _authSessionService;
    private readonly ICurrentUser _currentUser;

    public LogoutHandler(IAuthSessionService authSessionService, ICurrentUser currentUser)
    {
        _authSessionService = authSessionService;
        _currentUser = currentUser;
    }

    public async Task<Result> HandleAsync(LogoutRequest request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result.Failure(Error.Unauthorized(
                OwnershipChecks.UnauthorizedCode,
                "Authentication is required."));
        }

        return await _authSessionService.LogoutAsync(_currentUser.UserId.Value, request.RefreshToken, cancellationToken);
    }
}
