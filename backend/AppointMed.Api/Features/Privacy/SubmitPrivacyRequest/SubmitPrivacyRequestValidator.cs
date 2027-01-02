using FluentValidation;

namespace AppointMed.Api.Features.Privacy.SubmitPrivacyRequest;

public sealed class SubmitPrivacyRequestValidator : AbstractValidator<SubmitPrivacyRequestRequest>
{
    public SubmitPrivacyRequestValidator()
    {
        RuleFor(request => request.Type).IsInEnum();
    }
}
