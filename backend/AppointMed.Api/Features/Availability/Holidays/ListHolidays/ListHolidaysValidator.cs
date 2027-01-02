using FluentValidation;

namespace AppointMed.Api.Features.Availability.Holidays.ListHolidays;

public sealed class ListHolidaysValidator : AbstractValidator<ListHolidaysRequest>
{
    public ListHolidaysValidator()
    {
        RuleFor(request => request)
            .Must(request => request.From is null || request.To is null || request.To >= request.From)
            .WithName("dateRange")
            .WithMessage("The end date must be on or after the start date.");
    }
}
