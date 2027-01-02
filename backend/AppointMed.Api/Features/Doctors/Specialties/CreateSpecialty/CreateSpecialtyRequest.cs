namespace AppointMed.Api.Features.Doctors.Specialties.CreateSpecialty;

public sealed class CreateSpecialtyRequest
{
    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }
}
