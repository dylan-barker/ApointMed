using FluentValidation;

namespace AppointMed.Api.Features.Samples.GetGreeting;

public sealed class GetGreetingValidator : AbstractValidator<GetGreetingRequest>
{
    public GetGreetingValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .MaximumLength(100);
    }
}
