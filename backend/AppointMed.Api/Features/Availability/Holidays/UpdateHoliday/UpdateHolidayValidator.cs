using FluentValidation;

namespace AppointMed.Api.Features.Availability.Holidays.UpdateHoliday;

public sealed class UpdateHolidayValidator : AbstractValidator<UpdateHolidayRequest>
{
    public UpdateHolidayValidator()
    {
        RuleFor(request => request.Date)
            .NotEqual(default(DateOnly))
            .WithMessage("A holiday date is required.");

        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(150);
    }
}
