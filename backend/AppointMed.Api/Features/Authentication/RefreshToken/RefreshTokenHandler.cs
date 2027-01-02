using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Authentication;

namespace AppointMed.Api.Features.Authentication.RefreshToken;

public sealed class RefreshTokenHandler : IRequestHandler<RefreshTokenRequest, Result<AuthResponse>>
{
    private readonly IAuthSessionService _authSessionService;

    public RefreshTokenHandler(IAuthSessionService authSessionService)
    {
        _authSessionService = authSessionService;
    }

    public Task<Result<AuthResponse>> HandleAsync(RefreshTokenRequest request, CancellationToken cancellationToken) =>
        _authSessionService.RefreshAsync(request.RefreshToken, cancellationToken);
}
