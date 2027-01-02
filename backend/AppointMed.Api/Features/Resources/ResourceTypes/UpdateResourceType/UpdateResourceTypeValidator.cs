using FluentValidation;

namespace AppointMed.Api.Features.Resources.ResourceTypes.UpdateResourceType;

public sealed class UpdateResourceTypeValidator : AbstractValidator<UpdateResourceTypeRequest>
{
    public UpdateResourceTypeValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(request => request.Description)
            .MaximumLength(500)
            .When(request => request.Description is not null);
    }
}
