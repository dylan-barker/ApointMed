using FluentValidation;

namespace AppointMed.Api.Features.Administration.Reports.GetReport;

public sealed class GetReportValidator : AbstractValidator<GetReportRequest>
{
    public GetReportValidator()
    {
        RuleFor(request => request.From)
            .NotEqual(default(DateOnly))
            .WithMessage("A start date is required.");

        RuleFor(request => request.To)
            .NotEqual(default(DateOnly))
            .WithMessage("An end date is required.");

        RuleFor(request => request.To)
            .GreaterThanOrEqualTo(request => request.From)
            .WithMessage("The end date must be on or after the start date.");

        RuleFor(request => request)
            .Must(request =>
                request.To.DayNumber - request.From.DayNumber + 1 <= GetReportRequest.MaxDateRangeDays)
            .WithName("dateRange")
            .WithMessage($"The date range must not exceed {GetReportRequest.MaxDateRangeDays} days.");
    }
}
