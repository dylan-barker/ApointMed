namespace AppointMed.Api.Features.Availability.WorkingHours.DeactivateWorkingHours;

public sealed record DeactivateWorkingHoursRequest
{
    public Guid DoctorId { get; init; }

    public Guid Id { get; init; }
}
