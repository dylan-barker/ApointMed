using FluentValidation;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.ListScheduleExceptions;

public sealed class ListScheduleExceptionsValidator : AbstractValidator<ListScheduleExceptionsRequest>
{
    public ListScheduleExceptionsValidator()
    {
        RuleFor(request => request)
            .Must(request => request.From is null || request.To is null || request.To >= request.From)
            .WithName("dateRange")
            .WithMessage("The end date must be on or after the start date.");
    }
}
