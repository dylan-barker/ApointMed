namespace AppointMed.Api.Domain.Entities;

public sealed class WorkingHours : AuditableEntity
{
    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public bool IsActive { get; set; } = true;
}
