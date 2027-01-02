using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Resources.ResourceTypes.UpdateResourceType;

public sealed class UpdateResourceTypeHandler
    : IRequestHandler<UpdateResourceTypeRequest, Result<ResourceTypeResponse>>
{
    private readonly AppDbContext _db;

    public UpdateResourceTypeHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ResourceTypeResponse>> HandleAsync(
        UpdateResourceTypeRequest request,
        CancellationToken cancellationToken)
    {
        var resourceType = await _db.ResourceTypes.SingleOrDefaultAsync(
            candidate => candidate.Id == request.Id,
            cancellationToken);
        if (resourceType is null)
        {
            return Result<ResourceTypeResponse>.Failure(
                Error.NotFound("resource_type_not_found", "Resource type was not found."));
        }

        var name = request.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (await _db.ResourceTypes.AnyAsync(
                candidate => candidate.Id != resourceType.Id && candidate.Name.ToLower() == normalized,
                cancellationToken))
        {
            return Result<ResourceTypeResponse>.Failure(
                Error.Conflict("resource_type_already_exists", "A resource type with this name already exists."));
        }

        resourceType.Name = name;
        resourceType.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        resourceType.IsActive = request.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<ResourceTypeResponse>.Success(ResourceResponseFactory.ToResponse(resourceType));
    }
}
