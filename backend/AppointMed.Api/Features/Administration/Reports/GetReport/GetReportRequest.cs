namespace AppointMed.Api.Features.Administration.Reports.GetReport;

public sealed class GetReportRequest
{
    public const int MaxDateRangeDays = 366;

    public DateOnly From { get; init; }

    public DateOnly To { get; init; }
}
