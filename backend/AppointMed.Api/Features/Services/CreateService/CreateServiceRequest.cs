namespace AppointMed.Api.Features.Services.CreateService;

public sealed class CreateServiceRequest
{
    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public int DurationMinutes { get; init; }

    public decimal Price { get; init; }

    public IReadOnlyList<Guid> RequiredResourceTypeIds { get; init; } = [];

    public IReadOnlyList<Guid> DoctorIds { get; init; } = [];
}
