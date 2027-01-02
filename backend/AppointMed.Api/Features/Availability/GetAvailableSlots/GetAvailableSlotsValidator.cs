using FluentValidation;

namespace AppointMed.Api.Features.Availability.GetAvailableSlots;

public sealed class GetAvailableSlotsValidator : AbstractValidator<GetAvailableSlotsRequest>
{
    public GetAvailableSlotsValidator()
    {
        RuleFor(request => request.DoctorId)
            .NotEmpty();

        RuleFor(request => request.ServiceId)
            .NotEmpty();

        RuleFor(request => request.Date)
            .NotEqual(default(DateOnly))
            .WithMessage("A date is required.");
    }
}
