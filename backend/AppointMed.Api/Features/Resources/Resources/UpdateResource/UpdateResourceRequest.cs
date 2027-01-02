using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Resources.Resources.UpdateResource;

public sealed record UpdateResourceRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public Guid ResourceTypeId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Capacity { get; init; } = 1;

    public bool IsActive { get; init; } = true;
}
