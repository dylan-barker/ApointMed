using FluentValidation;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.UpdateBlockedPeriod;

public sealed class UpdateBlockedPeriodValidator : AbstractValidator<UpdateBlockedPeriodRequest>
{
    public UpdateBlockedPeriodValidator()
    {
        RuleFor(request => request.EndDateTimeUtc)
            .GreaterThan(request => request.StartDateTimeUtc)
            .WithMessage("The end time must be after the start time.");

        RuleFor(request => request.Reason)
            .NotEmpty()
            .MaximumLength(500);
    }
}
