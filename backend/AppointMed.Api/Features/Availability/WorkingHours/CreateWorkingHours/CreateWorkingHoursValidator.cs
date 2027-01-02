using FluentValidation;

namespace AppointMed.Api.Features.Availability.WorkingHours.CreateWorkingHours;

public sealed class CreateWorkingHoursValidator : AbstractValidator<CreateWorkingHoursRequest>
{
    public CreateWorkingHoursValidator()
    {
        RuleFor(request => request.DayOfWeek)
            .IsInEnum();

        RuleFor(request => request.EndTime)
            .GreaterThan(request => request.StartTime)
            .WithMessage("The end time must be after the start time.");
    }
}
