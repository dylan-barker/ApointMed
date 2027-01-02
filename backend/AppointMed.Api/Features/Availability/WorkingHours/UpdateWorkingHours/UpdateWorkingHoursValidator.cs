using FluentValidation;

namespace AppointMed.Api.Features.Availability.WorkingHours.UpdateWorkingHours;

public sealed class UpdateWorkingHoursValidator : AbstractValidator<UpdateWorkingHoursRequest>
{
    public UpdateWorkingHoursValidator()
    {
        RuleFor(request => request.DayOfWeek)
            .IsInEnum();

        RuleFor(request => request.EndTime)
            .GreaterThan(request => request.StartTime)
            .WithMessage("The end time must be after the start time.");
    }
}
