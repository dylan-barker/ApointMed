using FluentValidation;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.CreateBlockedPeriod;

public sealed class CreateBlockedPeriodValidator : AbstractValidator<CreateBlockedPeriodRequest>
{
    public CreateBlockedPeriodValidator()
    {
        RuleFor(request => request.EndDateTimeUtc)
            .GreaterThan(request => request.StartDateTimeUtc)
            .WithMessage("The end time must be after the start time.");

        RuleFor(request => request.Reason)
            .NotEmpty()
            .MaximumLength(500);
    }
}
