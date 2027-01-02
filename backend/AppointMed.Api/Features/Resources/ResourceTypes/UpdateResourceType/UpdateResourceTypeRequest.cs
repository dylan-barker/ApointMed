using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Resources.ResourceTypes.UpdateResourceType;

public sealed record UpdateResourceTypeRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool IsActive { get; init; } = true;
}
