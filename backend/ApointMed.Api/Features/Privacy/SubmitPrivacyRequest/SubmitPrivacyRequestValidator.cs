using FluentValidation;

namespace ApointMed.Api.Features.Privacy.SubmitPrivacyRequest;

public sealed class SubmitPrivacyRequestValidator : AbstractValidator<SubmitPrivacyRequestRequest>
{
    public SubmitPrivacyRequestValidator()
    {
        RuleFor(request => request.Type).IsInEnum();
    }
}
