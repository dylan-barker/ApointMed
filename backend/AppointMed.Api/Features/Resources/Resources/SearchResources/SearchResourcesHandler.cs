using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Search;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Resources.Resources.SearchResources;

public sealed class SearchResourcesHandler
    : IRequestHandler<SearchResourcesRequest, Result<PagedResult<ResourceSummaryResponse>>>
{
    private readonly AppDbContext _db;

    public SearchResourcesHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<PagedResult<ResourceSummaryResponse>>> HandleAsync(
        SearchResourcesRequest request,
        CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var query = _db.Resources
            .AsNoTracking()
            .Include(resource => resource.ResourceType)
            .AsQueryable();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(resource => EF.Functions.ILike(resource.Name, pattern));
        }

        if (request.ResourceTypeId is not null)
        {
            query = query.Where(resource => resource.ResourceTypeId == request.ResourceTypeId.Value);
        }

        if (request.IsActive is not null)
        {
            query = query.Where(resource => resource.IsActive == request.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var resources = await query
            .OrderBy(resource => resource.ResourceType!.Name)
            .ThenBy(resource => resource.Name)
            .ThenBy(resource => resource.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = resources.Select(ResourceResponseFactory.ToSummary).ToArray();
        return Result<PagedResult<ResourceSummaryResponse>>.Success(
            new PagedResult<ResourceSummaryResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
