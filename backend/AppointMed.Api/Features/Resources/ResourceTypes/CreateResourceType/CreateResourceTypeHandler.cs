using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Resources.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Resources.ResourceTypes.CreateResourceType;

public sealed class CreateResourceTypeHandler
    : IRequestHandler<CreateResourceTypeRequest, Result<ResourceTypeResponse>>
{
    private readonly AppDbContext _db;

    public CreateResourceTypeHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ResourceTypeResponse>> HandleAsync(
        CreateResourceTypeRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (await _db.ResourceTypes.AnyAsync(
                resourceType => resourceType.Name.ToLower() == normalized,
                cancellationToken))
        {
            return Result<ResourceTypeResponse>.Failure(
                Error.Conflict("resource_type_already_exists", "A resource type with this name already exists."));
        }

        var resourceType = new ResourceType
        {
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            IsActive = true,
        };

        _db.ResourceTypes.Add(resourceType);
        await _db.SaveChangesAsync(cancellationToken);

        return Result<ResourceTypeResponse>.Success(ResourceResponseFactory.ToResponse(resourceType));
    }
}
