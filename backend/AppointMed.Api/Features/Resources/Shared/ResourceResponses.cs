using AppointMed.Api.Domain.Entities;

namespace AppointMed.Api.Features.Resources.Shared;

public sealed record ResourceTypeResponse(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ResourceResponse(
    Guid Id,
    Guid ResourceTypeId,
    string ResourceTypeName,
    string Name,
    int Capacity,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ResourceSummaryResponse(
    Guid Id,
    Guid ResourceTypeId,
    string ResourceTypeName,
    string Name,
    int Capacity,
    bool IsActive);

public static class ResourceResponseFactory
{
    public static ResourceTypeResponse ToResponse(ResourceType resourceType) =>
        new(
            resourceType.Id,
            resourceType.Name,
            resourceType.Description,
            resourceType.IsActive,
            resourceType.CreatedAtUtc,
            resourceType.UpdatedAtUtc);

    public static ResourceResponse ToResponse(Resource resource) =>
        new(
            resource.Id,
            resource.ResourceTypeId,
            resource.ResourceType?.Name ?? string.Empty,
            resource.Name,
            resource.Capacity,
            resource.IsActive,
            resource.CreatedAtUtc,
            resource.UpdatedAtUtc);

    public static ResourceSummaryResponse ToSummary(Resource resource) =>
        new(
            resource.Id,
            resource.ResourceTypeId,
            resource.ResourceType?.Name ?? string.Empty,
            resource.Name,
            resource.Capacity,
            resource.IsActive);
}
