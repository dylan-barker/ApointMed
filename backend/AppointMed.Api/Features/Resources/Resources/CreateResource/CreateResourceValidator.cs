using FluentValidation;

namespace AppointMed.Api.Features.Resources.Resources.CreateResource;

public sealed class CreateResourceValidator : AbstractValidator<CreateResourceRequest>
{
    public CreateResourceValidator()
    {
        RuleFor(request => request.ResourceTypeId)
            .NotEmpty();

        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(request => request.Capacity)
            .GreaterThan(0);
    }
}
