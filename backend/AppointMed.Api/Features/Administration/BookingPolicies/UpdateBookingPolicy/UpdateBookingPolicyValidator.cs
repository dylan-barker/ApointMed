using FluentValidation;

namespace AppointMed.Api.Features.Administration.BookingPolicies.UpdateBookingPolicy;

public sealed class UpdateBookingPolicyValidator : AbstractValidator<UpdateBookingPolicyRequest>
{
    public UpdateBookingPolicyValidator()
    {
        RuleFor(request => request.ClinicTimeZoneId)
            .NotEmpty()
            .MaximumLength(100)
            .Must(BeValidTimeZone)
            .WithMessage("Clinic time zone must be a valid IANA time zone identifier.");

        RuleFor(request => request.PendingHoldHours)
            .InclusiveBetween(1, 8760);

        RuleFor(request => request.PendingExpiryBeforeAppointmentMinutes)
            .InclusiveBetween(1, 525600);

        RuleFor(request => request.PatientCancellationCutoffHours)
            .InclusiveBetween(1, 8760);

        RuleFor(request => request.MinimumBookingNoticeMinutes)
            .InclusiveBetween(1, 525600);

        RuleFor(request => request.BookingWindowDays)
            .InclusiveBetween(1, 3650);

        RuleFor(request => request.SlotIntervalMinutes)
            .InclusiveBetween(1, 1440);

        RuleFor(request => request.MinimumBookingNoticeMinutes)
            .Must((request, notice) => notice < request.BookingWindowDays * 24 * 60)
            .WithMessage("The minimum booking notice must be shorter than the booking window.")
            .When(request => request.BookingWindowDays > 0 && request.MinimumBookingNoticeMinutes > 0);
    }

    private static bool BeValidTimeZone(string timeZoneId)
    {
        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            return true;
        }
        catch (Exception exception) when (exception is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return false;
        }
    }
}
