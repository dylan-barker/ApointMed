using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Resources.Resources.UpdateResource;

public sealed class UpdateResourceHandler
    : IRequestHandler<UpdateResourceRequest, Result<ResourceResponse>>
{
    private readonly AppDbContext _db;

    public UpdateResourceHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ResourceResponse>> HandleAsync(
        UpdateResourceRequest request,
        CancellationToken cancellationToken)
    {
        var resource = await _db.Resources
            .Include(candidate => candidate.ResourceType)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (resource is null)
        {
            return Result<ResourceResponse>.Failure(
                Error.NotFound("resource_not_found", "Resource was not found."));
        }

        var resourceType = await _db.ResourceTypes.SingleOrDefaultAsync(
            candidate => candidate.Id == request.ResourceTypeId,
            cancellationToken);
        if (resourceType is null)
        {
            return Result<ResourceResponse>.Failure(
                Error.Validation(
                    ValidationErrorCodes.ValidationFailed,
                    "One or more validation errors occurred.",
                    new Dictionary<string, string[]>
                    {
                        ["resourceTypeId"] = ["The specified resource type was not found."],
                    }));
        }

        var name = request.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (await _db.Resources.AnyAsync(
                candidate => candidate.Id != resource.Id &&
                             candidate.ResourceTypeId == resourceType.Id &&
                             candidate.Name.ToLower() == normalized,
                cancellationToken))
        {
            return Result<ResourceResponse>.Failure(
                Error.Conflict(
                    "resource_already_exists",
                    "A resource with this name already exists for the resource type."));
        }

        resource.ResourceTypeId = resourceType.Id;
        resource.ResourceType = resourceType;
        resource.Name = name;
        resource.Capacity = request.Capacity;
        resource.IsActive = request.IsActive;
        await _db.SaveChangesAsync(cancellationToken);

        return Result<ResourceResponse>.Success(ResourceResponseFactory.ToResponse(resource));
    }
}
