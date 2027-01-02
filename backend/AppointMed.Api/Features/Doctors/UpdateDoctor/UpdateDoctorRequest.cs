using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Doctors.UpdateDoctor;

public sealed record UpdateDoctorRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public string Email { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string? PhoneNumber { get; init; }

    public string? PracticeNumber { get; init; }

    public string? Bio { get; init; }

    public int Capacity { get; init; } = 1;

    public bool IsActive { get; init; } = true;

    public IReadOnlyList<Guid> SpecialtyIds { get; init; } = [];

    public IReadOnlyList<Guid> ServiceIds { get; init; } = [];
}
