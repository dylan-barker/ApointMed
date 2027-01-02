using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Services.UpdateService;

public sealed record UpdateServiceRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public int DurationMinutes { get; init; }

    public decimal Price { get; init; }

    public bool IsActive { get; init; } = true;

    public IReadOnlyList<Guid> RequiredResourceTypeIds { get; init; } = [];

    public IReadOnlyList<Guid> DoctorIds { get; init; } = [];
}
