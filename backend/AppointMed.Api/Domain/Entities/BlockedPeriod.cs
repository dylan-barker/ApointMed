namespace AppointMed.Api.Domain.Entities;

public sealed class BlockedPeriod : AuditableEntity
{
    public Guid DoctorId { get; set; }

    public Doctor Doctor { get; set; } = null!;

    public DateTime StartDateTimeUtc { get; set; }

    public DateTime EndDateTimeUtc { get; set; }

    public string Reason { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
