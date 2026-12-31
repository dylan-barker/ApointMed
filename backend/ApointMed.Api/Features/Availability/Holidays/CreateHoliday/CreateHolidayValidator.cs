using FluentValidation;

namespace ApointMed.Api.Features.Availability.Holidays.CreateHoliday;

public sealed class CreateHolidayValidator : AbstractValidator<CreateHolidayRequest>
{
    public CreateHolidayValidator()
    {
        RuleFor(request => request.Date)
            .NotEqual(default(DateOnly))
            .WithMessage("A holiday date is required.");

        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(150);
    }
}
