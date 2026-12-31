using FluentValidation;

namespace ApointMed.Api.Features.Doctors.Specialties.UpdateSpecialty;

public sealed class UpdateSpecialtyValidator : AbstractValidator<UpdateSpecialtyRequest>
{
    public UpdateSpecialtyValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Description)
            .MaximumLength(500)
            .When(request => request.Description is not null);
    }
}
