using AppointMed.Api.Domain.Enums;
using FluentValidation;

namespace AppointMed.Api.Features.Bookings.GetBookings;

public sealed class GetBookingsValidator : AbstractValidator<GetBookingsRequest>
{
    public GetBookingsValidator()
    {
        RuleFor(request => request.DoctorId)
            .NotEmpty()
            .When(request => request.DoctorId is not null);

        RuleFor(request => request.CustomerId)
            .NotEmpty()
            .When(request => request.CustomerId is not null);

        RuleFor(request => request.Status)
            .Must(BeValidStatus)
            .When(request => request.Status is not null)
            .WithMessage("The status filter is not valid.");

        RuleFor(request => request)
            .Must(request => request.From is null || request.To is null || request.To >= request.From)
            .WithName("dateRange")
            .WithMessage("The end date must be on or after the start date.");
    }

    private static bool BeValidStatus(string? status) =>
        Enum.TryParse<BookingStatus>(status, ignoreCase: true, out var parsed) &&
        Enum.IsDefined(parsed);
}
