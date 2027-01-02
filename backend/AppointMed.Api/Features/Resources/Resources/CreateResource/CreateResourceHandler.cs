using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Resources.Resources.CreateResource;

public sealed class CreateResourceHandler : IRequestHandler<CreateResourceRequest, Result<ResourceResponse>>
{
    private readonly AppDbContext _db;

    public CreateResourceHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ResourceResponse>> HandleAsync(
        CreateResourceRequest request,
        CancellationToken cancellationToken)
    {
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
                resource => resource.ResourceTypeId == resourceType.Id &&
                            resource.Name.ToLower() == normalized,
                cancellationToken))
        {
            return Result<ResourceResponse>.Failure(
                Error.Conflict(
                    "resource_already_exists",
                    "A resource with this name already exists for the resource type."));
        }

        var resource = new Resource
        {
            ResourceTypeId = resourceType.Id,
            ResourceType = resourceType,
            Name = name,
            Capacity = request.Capacity,
            IsActive = true,
        };

        _db.Resources.Add(resource);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<ResourceResponse>.Success(ResourceResponseFactory.ToResponse(resource));
    }
}
