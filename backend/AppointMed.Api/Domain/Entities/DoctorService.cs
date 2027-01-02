namespace AppointMed.Api.Domain.Entities;

public sealed class DoctorService
{
    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public Guid ServiceId { get; set; }

    public Service Service { get; set; } = null!;
}
