using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Search;
using AppointMed.Api.Features.Privacy.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Privacy.ListPrivacyRequests;

public sealed class ListPrivacyRequestsHandler
    : IRequestHandler<ListPrivacyRequestsRequest, Result<PagedResult<AdminPrivacyRequestResponse>>>
{
    private readonly AppDbContext _db;

    public ListPrivacyRequestsHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<PagedResult<AdminPrivacyRequestResponse>>> HandleAsync(
        ListPrivacyRequestsRequest request,
        CancellationToken cancellationToken)
    {
        var query = _db.PrivacyRequests
            .AsNoTracking()
            .Include(candidate => candidate.User)
            .AsQueryable();

        if (request.Type is not null)
        {
            query = query.Where(candidate => candidate.Type == request.Type.Value);
        }

        if (request.Status is not null)
        {
            query = query.Where(candidate => candidate.Status == request.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var pattern = SearchPattern.Contains(request.Search.Trim());
            query = query.Where(candidate =>
                EF.Functions.ILike(candidate.User.FirstName, pattern) ||
                EF.Functions.ILike(candidate.User.LastName, pattern) ||
                EF.Functions.ILike(candidate.User.Email!, pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var requests = await query
            .OrderByDescending(candidate => candidate.CreatedAtUtc)
            .ThenBy(candidate => candidate.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = requests
            .Select(candidate => PrivacyResponseFactory.ToAdminResponse(candidate, candidate.User))
            .ToArray();

        return Result<PagedResult<AdminPrivacyRequestResponse>>.Success(
            new PagedResult<AdminPrivacyRequestResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
