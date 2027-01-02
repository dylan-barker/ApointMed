namespace AppointMed.Api.Domain.Entities;

public sealed class BookingPolicy : IAuditableEntity
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;

    public string ClinicTimeZoneId { get; set; } = "Africa/Johannesburg";

    public int PendingHoldHours { get; set; } = 24;

    public int PendingExpiryBeforeAppointmentMinutes { get; set; } = 120;

    public int PatientCancellationCutoffHours { get; set; } = 24;

    public int MinimumBookingNoticeMinutes { get; set; } = 120;

    public int BookingWindowDays { get; set; } = 60;

    public int SlotIntervalMinutes { get; set; } = 15;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
