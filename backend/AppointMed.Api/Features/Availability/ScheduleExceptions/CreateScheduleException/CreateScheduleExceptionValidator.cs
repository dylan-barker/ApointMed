using FluentValidation;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.CreateScheduleException;

public sealed class CreateScheduleExceptionValidator : AbstractValidator<CreateScheduleExceptionRequest>
{
    public CreateScheduleExceptionValidator()
    {
        RuleFor(request => request.Date)
            .NotEqual(default(DateOnly))
            .WithMessage("A date is required.");

        RuleFor(request => request.Reason)
            .MaximumLength(500)
            .When(request => request.Reason is not null);

        RuleFor(request => request.StartTime)
            .NotNull()
            .When(request => request.IsAvailable)
            .WithMessage("A start time is required when the doctor is available.");

        RuleFor(request => request.EndTime)
            .NotNull()
            .When(request => request.IsAvailable)
            .WithMessage("An end time is required when the doctor is available.");

        RuleFor(request => request.EndTime)
            .GreaterThan(request => request.StartTime)
            .When(request => request.IsAvailable && request.StartTime is not null && request.EndTime is not null)
            .WithMessage("The end time must be after the start time.");

        RuleFor(request => request.StartTime)
            .Null()
            .When(request => !request.IsAvailable)
            .WithMessage("A start time is not allowed when the doctor is unavailable.");

        RuleFor(request => request.EndTime)
            .Null()
            .When(request => !request.IsAvailable)
            .WithMessage("An end time is not allowed when the doctor is unavailable.");
    }
}
