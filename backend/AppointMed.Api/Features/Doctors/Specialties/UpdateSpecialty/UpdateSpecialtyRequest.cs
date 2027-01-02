using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Doctors.Specialties.UpdateSpecialty;

public sealed record UpdateSpecialtyRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool IsActive { get; init; } = true;
}
