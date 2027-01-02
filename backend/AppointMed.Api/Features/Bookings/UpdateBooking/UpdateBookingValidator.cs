using FluentValidation;

namespace AppointMed.Api.Features.Bookings.UpdateBooking;

public sealed class UpdateBookingValidator : AbstractValidator<UpdateBookingRequest>
{
    public UpdateBookingValidator()
    {
        RuleFor(request => request.DoctorId)
            .NotEmpty()
            .When(request => request.DoctorId is not null);

        RuleFor(request => request.ServiceId)
            .NotEmpty()
            .When(request => request.ServiceId is not null);

        RuleFor(request => request.StartDateTimeUtc)
            .NotEqual(default(DateTimeOffset))
            .When(request => request.StartDateTimeUtc is not null);

        RuleFor(request => request.Notes)
            .MaximumLength(2000)
            .When(request => request.Notes is not null);
    }
}
