using AppointMed.Api.Domain.Enums;
using FluentValidation;

namespace AppointMed.Api.Features.Privacy.ResolvePrivacyRequest;

public sealed class ResolvePrivacyRequestValidator : AbstractValidator<ResolvePrivacyRequestRequest>
{
    public ResolvePrivacyRequestValidator()
    {
        RuleFor(request => request.Status)
            .Must(status => status is PrivacyRequestStatus.Completed or PrivacyRequestStatus.Rejected)
            .WithMessage("Status must be Completed or Rejected.");
        RuleFor(request => request.Resolution).MaximumLength(2000);
    }
}
