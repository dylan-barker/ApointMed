namespace AppointMed.Api.Domain.Entities;

public sealed class Specialty : AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<DoctorSpecialty> Doctors { get; set; } = new List<DoctorSpecialty>();
}
