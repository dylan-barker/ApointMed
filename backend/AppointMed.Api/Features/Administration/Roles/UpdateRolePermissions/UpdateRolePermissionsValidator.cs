using FluentValidation;

namespace AppointMed.Api.Features.Administration.Roles.UpdateRolePermissions;

public sealed class UpdateRolePermissionsValidator : AbstractValidator<UpdateRolePermissionsRequest>
{
    public UpdateRolePermissionsValidator()
    {
        RuleFor(request => request.Permissions)
            .NotNull()
            .Must(permissions => permissions.Distinct(StringComparer.Ordinal).Count() == permissions.Count)
            .WithMessage("Permission names must not be repeated.");

        RuleForEach(request => request.Permissions)
            .NotEmpty()
            .MaximumLength(100);
    }
}
