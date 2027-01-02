using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Domain.Entities;

public sealed class Doctor : AuditableEntity
{
    public Guid UserId { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public string? PracticeNumber { get; set; }

    public string? Bio { get; set; }

    public int Capacity { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    public ICollection<DoctorSpecialty> Specialties { get; set; } = new List<DoctorSpecialty>();

    public ICollection<DoctorService> Services { get; set; } = new List<DoctorService>();

    public ICollection<WorkingHours> WorkingHours { get; set; } = new List<WorkingHours>();

    public ICollection<ScheduleException> ScheduleExceptions { get; set; } = new List<ScheduleException>();

    public ICollection<BlockedPeriod> BlockedPeriods { get; set; } = new List<BlockedPeriod>();

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
