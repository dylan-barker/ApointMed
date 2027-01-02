using FluentValidation;

namespace AppointMed.Api.Features.Services.CreateService;

public sealed class CreateServiceValidator : AbstractValidator<CreateServiceRequest>
{
    public CreateServiceValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(request => request.Description)
            .MaximumLength(1000)
            .When(request => request.Description is not null);

        RuleFor(request => request.DurationMinutes)
            .GreaterThan(0)
            .LessThanOrEqualTo(24 * 60);

        RuleFor(request => request.Price)
            .GreaterThanOrEqualTo(0m)
            .PrecisionScale(10, 2, ignoreTrailingZeros: true);
    }
}
