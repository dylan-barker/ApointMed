using AppointMed.Api.Infrastructure.Availability;
using FluentValidation;

namespace AppointMed.Api.Features.Availability.GetAvailableDates;

public sealed class GetAvailableDatesValidator : AbstractValidator<GetAvailableDatesRequest>
{
    public GetAvailableDatesValidator()
    {
        RuleFor(request => request.DoctorId)
            .NotEmpty();

        RuleFor(request => request.ServiceId)
            .NotEmpty();

        RuleFor(request => request.From)
            .NotEqual(default(DateOnly))
            .WithMessage("A start date is required.");

        RuleFor(request => request.To)
            .NotEqual(default(DateOnly))
            .WithMessage("An end date is required.");

        RuleFor(request => request.To)
            .GreaterThanOrEqualTo(request => request.From)
            .WithMessage("The end date must be on or after the start date.");

        RuleFor(request => request)
            .Must(request => request.To.DayNumber - request.From.DayNumber + 1 <= AvailabilityLimits.MaxDateRangeDays)
            .WithName("dateRange")
            .WithMessage($"The date range must not exceed {AvailabilityLimits.MaxDateRangeDays} days.");
    }
}
