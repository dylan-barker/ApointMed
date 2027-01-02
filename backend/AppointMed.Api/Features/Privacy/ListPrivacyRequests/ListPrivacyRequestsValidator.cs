using FluentValidation;

namespace AppointMed.Api.Features.Privacy.ListPrivacyRequests;

public sealed class ListPrivacyRequestsValidator : AbstractValidator<ListPrivacyRequestsRequest>
{
    public ListPrivacyRequestsValidator()
    {
        RuleFor(request => request.Type).IsInEnum().When(request => request.Type is not null);
        RuleFor(request => request.Status).IsInEnum().When(request => request.Status is not null);
    }
}
