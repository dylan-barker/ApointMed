using FluentValidation;

namespace AppointMed.Api.Features.Bookings.CreateBooking;

public sealed class CreateBookingValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingValidator()
    {
        RuleFor(request => request.DoctorId)
            .NotEmpty();

        RuleFor(request => request.ServiceId)
            .NotEmpty();

        RuleFor(request => request.StartDateTimeUtc)
            .NotEqual(default(DateTimeOffset));

        RuleFor(request => request.Notes)
            .MaximumLength(2000)
            .When(request => request.Notes is not null);
    }
}
