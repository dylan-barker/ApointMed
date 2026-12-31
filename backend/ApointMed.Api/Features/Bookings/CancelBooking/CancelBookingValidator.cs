using FluentValidation;

namespace ApointMed.Api.Features.Bookings.CancelBooking;

public sealed class CancelBookingValidator : AbstractValidator<CancelBookingRequest>
{
    public CancelBookingValidator()
    {
        RuleFor(request => request.Reason)
            .IsInEnum()
            .When(request => request.Reason is not null);
    }
}
