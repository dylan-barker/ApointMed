using FluentValidation;

namespace AppointMed.Api.Features.Doctors.UpdateDoctor;

public sealed class UpdateDoctorValidator : AbstractValidator<UpdateDoctorRequest>
{
    public UpdateDoctorValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(254);

        RuleFor(request => request.FirstName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.LastName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.PhoneNumber)
            .MaximumLength(32)
            .When(request => request.PhoneNumber is not null);

        RuleFor(request => request.PracticeNumber)
            .MaximumLength(50)
            .When(request => request.PracticeNumber is not null);

        RuleFor(request => request.Bio)
            .MaximumLength(2000)
            .When(request => request.Bio is not null);

        RuleFor(request => request.Capacity)
            .GreaterThan(0);
    }
}
