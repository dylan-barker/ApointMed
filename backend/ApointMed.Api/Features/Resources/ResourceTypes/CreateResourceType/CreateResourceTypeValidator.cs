using FluentValidation;

namespace ApointMed.Api.Features.Resources.ResourceTypes.CreateResourceType;

public sealed class CreateResourceTypeValidator : AbstractValidator<CreateResourceTypeRequest>
{
    public CreateResourceTypeValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Description)
            .MaximumLength(500)
            .When(request => request.Description is not null);
    }
}
