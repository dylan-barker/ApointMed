namespace AppointMed.Api.Features.Availability.ScheduleExceptions.ListScheduleExceptions;

public sealed class ListScheduleExceptionsRequest
{
    public Guid DoctorId { get; init; }

    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }
}
