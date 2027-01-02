using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Privacy.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Privacy.ListMyPrivacyRequests;

public sealed class ListMyPrivacyRequestsHandler
    : IRequestHandler<ListMyPrivacyRequestsRequest, Result<IReadOnlyList<PrivacyRequestResponse>>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public ListMyPrivacyRequestsHandler(AppDbContext db, ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<IReadOnlyList<PrivacyRequestResponse>>> HandleAsync(
        ListMyPrivacyRequestsRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<IReadOnlyList<PrivacyRequestResponse>>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."));
        }

        var requests = await _db.PrivacyRequests
            .AsNoTracking()
            .Where(candidate => candidate.UserId == _currentUser.UserId.Value)
            .OrderByDescending(candidate => candidate.CreatedAtUtc)
            .Select(candidate => new PrivacyRequestResponse(
                candidate.Id,
                candidate.Type,
                candidate.Status,
                candidate.Resolution,
                candidate.ResolvedAtUtc,
                candidate.CreatedAtUtc,
                candidate.UpdatedAtUtc))
            .ToArrayAsync(cancellationToken);

        return Result<IReadOnlyList<PrivacyRequestResponse>>.Success(requests);
    }
}
