using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Resources.Shared;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Resources.Resources.GetResource;

public sealed class GetResourceHandler : IRequestHandler<GetResourceRequest, Result<ResourceResponse>>
{
    private readonly AppDbContext _db;

    public GetResourceHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ResourceResponse>> HandleAsync(
        GetResourceRequest request,
        CancellationToken cancellationToken)
    {
        var resource = await _db.Resources
            .AsNoTracking()
            .Include(candidate => candidate.ResourceType)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (resource is null)
        {
            return Result<ResourceResponse>.Failure(
                Error.NotFound("resource_not_found", "Resource was not found."));
        }

        return Result<ResourceResponse>.Success(ResourceResponseFactory.ToResponse(resource));
    }
}
