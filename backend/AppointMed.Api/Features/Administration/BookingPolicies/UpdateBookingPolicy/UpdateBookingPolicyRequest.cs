namespace AppointMed.Api.Features.Administration.BookingPolicies.UpdateBookingPolicy;

public sealed record UpdateBookingPolicyRequest
{
    public string ClinicTimeZoneId { get; init; } = string.Empty;

    public int PendingHoldHours { get; init; }

    public int PendingExpiryBeforeAppointmentMinutes { get; init; }

    public int PatientCancellationCutoffHours { get; init; }

    public int MinimumBookingNoticeMinutes { get; init; }

    public int BookingWindowDays { get; init; }

    public int SlotIntervalMinutes { get; init; }
}
