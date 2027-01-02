using FluentValidation;

namespace AppointMed.Api.Features.Administration.Users.ListUsers;

public sealed class ListUsersValidator : AbstractValidator<ListUsersRequest>
{
    public ListUsersValidator()
    {
        RuleFor(request => request.Role)
            .IsInEnum()
            .When(request => request.Role is not null);
    }
}
