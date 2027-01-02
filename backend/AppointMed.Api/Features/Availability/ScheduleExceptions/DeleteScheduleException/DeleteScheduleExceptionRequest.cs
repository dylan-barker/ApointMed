namespace AppointMed.Api.Features.Availability.ScheduleExceptions.DeleteScheduleException;

public sealed record DeleteScheduleExceptionRequest
{
    public Guid DoctorId { get; init; }

    public Guid Id { get; init; }
}
