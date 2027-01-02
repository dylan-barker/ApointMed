namespace AppointMed.Api.Domain.Entities;

public sealed class Service : AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int DurationMinutes { get; set; }

    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<DoctorService> Doctors { get; set; } = new List<DoctorService>();

    public ICollection<ServiceResourceType> RequiredResourceTypes { get; set; } =
        new List<ServiceResourceType>();

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
