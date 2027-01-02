namespace AppointMed.Api.Domain.Entities;

public sealed class ScheduleException : AuditableEntity
{
    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DateOnly Date { get; set; }

    public bool IsAvailable { get; set; }

    public TimeOnly? StartTime { get; set; }

    public TimeOnly? EndTime { get; set; }

    public string? Reason { get; set; }
}
