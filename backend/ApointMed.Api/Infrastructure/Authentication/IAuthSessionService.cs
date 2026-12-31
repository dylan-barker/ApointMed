using ApointMed.Api.Common.Results;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Infrastructure.Authentication;

public interface IAuthSessionService
{
    Task<AuthResponse> IssueAsync(ApplicationUser user, CancellationToken cancellationToken = default);

    Task<Result<AuthResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<Result> LogoutAsync(Guid currentUserId, string refreshToken, CancellationToken cancellationToken = default);

    Task RevokeAllSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
}
