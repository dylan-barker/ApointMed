using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Authentication.GetCurrentUser;

public sealed class GetCurrentUserHandler : IRequestHandler<GetCurrentUserRequest, Result<CurrentUserResponse>>
{
    private readonly ICurrentUser _currentUser;
    private readonly AppDbContext _db;

    public GetCurrentUserHandler(ICurrentUser currentUser, AppDbContext db)
    {
        _currentUser = currentUser;
        _db = db;
    }

    public async Task<Result<CurrentUserResponse>> HandleAsync(
        GetCurrentUserRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<CurrentUserResponse>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."));
        }

        var user = await _db.Users
            .AsNoTracking()
            .Where(candidate => candidate.Id == _currentUser.UserId.Value && candidate.IsActive)
            .Select(candidate => new CurrentUserResponse(
                candidate.Id,
                candidate.Email ?? string.Empty,
                candidate.FirstName,
                candidate.LastName,
                _currentUser.Roles.OrderBy(role => role).ToArray(),
                _currentUser.Permissions.OrderBy(permission => permission).ToArray(),
                candidate.PrivacyConsentAtUtc,
                candidate.LastLoginAtUtc))
            .SingleOrDefaultAsync(cancellationToken);

        return user is null
            ? Result<CurrentUserResponse>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."))
            : Result<CurrentUserResponse>.Success(user);
    }
}
