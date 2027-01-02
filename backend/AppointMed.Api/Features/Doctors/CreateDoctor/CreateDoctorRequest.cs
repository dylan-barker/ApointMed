namespace AppointMed.Api.Features.Doctors.CreateDoctor;

public sealed class CreateDoctorRequest
{
    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string? PhoneNumber { get; init; }

    public string? PracticeNumber { get; init; }

    public string? Bio { get; init; }

    public int Capacity { get; init; } = 1;

    public IReadOnlyList<Guid> SpecialtyIds { get; init; } = [];

    public IReadOnlyList<Guid> ServiceIds { get; init; } = [];
}
