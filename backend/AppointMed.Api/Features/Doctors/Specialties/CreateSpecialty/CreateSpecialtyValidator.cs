using FluentValidation;

namespace AppointMed.Api.Features.Doctors.Specialties.CreateSpecialty;

public sealed class CreateSpecialtyValidator : AbstractValidator<CreateSpecialtyRequest>
{
    public CreateSpecialtyValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Description)
            .MaximumLength(500)
            .When(request => request.Description is not null);
    }
}
