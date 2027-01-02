using FluentValidation;

namespace AppointMed.Api.Features.Doctors.CreateDoctor;

public sealed class CreateDoctorValidator : AbstractValidator<CreateDoctorRequest>
{
    public CreateDoctorValidator()
    {
        RuleFor(request => request.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(254);

        RuleFor(request => request.Password)
            .NotEmpty()
            .MinimumLength(12)
            .MaximumLength(128)
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.")
            .Matches("[^a-zA-Z0-9]").WithMessage("Password must contain at least one non-alphanumeric character.");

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
