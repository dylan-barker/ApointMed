using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Infrastructure.Authentication;

namespace ApointMed.Api.Features.Authentication.RefreshToken;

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
