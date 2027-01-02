using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Infrastructure.Authentication;

public interface IAuthSessionService
{
    Task<AuthResponse> IssueAsync(ApplicationUser user, CancellationToken cancellationToken = default);

    Task<Result<AuthResponse>> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);

    Task<Result> LogoutAsync(Guid currentUserId, string refreshToken, CancellationToken cancellationToken = default);

    Task RevokeAllSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
}
