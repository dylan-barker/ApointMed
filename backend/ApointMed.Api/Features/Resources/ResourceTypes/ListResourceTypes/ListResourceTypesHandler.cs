using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Search;
using ApointMed.Api.Features.Resources.Shared;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Resources.ResourceTypes.ListResourceTypes;

public sealed class ListResourceTypesHandler
    : IRequestHandler<ListResourceTypesRequest, Result<PagedResult<ResourceTypeResponse>>>
{
    private readonly AppDbContext _db;

    public ListResourceTypesHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<PagedResult<ResourceTypeResponse>>> HandleAsync(
        ListResourceTypesRequest request,
        CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var query = _db.ResourceTypes.AsNoTracking().AsQueryable();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(resourceType => EF.Functions.ILike(resourceType.Name, pattern));
        }

        if (request.IsActive is not null)
        {
            query = query.Where(resourceType => resourceType.IsActive == request.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var resourceTypes = await query
            .OrderBy(resourceType => resourceType.Name)
            .ThenBy(resourceType => resourceType.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var items = resourceTypes.Select(ResourceResponseFactory.ToResponse).ToArray();
        return Result<PagedResult<ResourceTypeResponse>>.Success(
            new PagedResult<ResourceTypeResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
