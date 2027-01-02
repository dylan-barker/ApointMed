using FluentValidation;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.ListBlockedPeriods;

public sealed class ListBlockedPeriodsValidator : AbstractValidator<ListBlockedPeriodsRequest>
{
    public ListBlockedPeriodsValidator()
    {
        RuleFor(request => request)
            .Must(request => request.FromUtc is null || request.ToUtc is null || request.ToUtc >= request.FromUtc)
            .WithName("dateRange")
            .WithMessage("The end time must be on or after the start time.");
    }
}
