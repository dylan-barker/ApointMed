using FluentValidation;

namespace AppointMed.Api.Features.Resources.Resources.UpdateResource;

public sealed class UpdateResourceValidator : AbstractValidator<UpdateResourceRequest>
{
    public UpdateResourceValidator()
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
