using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Features.Administration.Reports.GetReport;

public sealed record ReportResponse(
    DateOnly From,
    DateOnly To,
    string TimeZoneId,
    int TotalBookings,
    IReadOnlyList<ReportStatusCount> BookingsByStatus,
    IReadOnlyList<ReportDoctorSummary> BookingsByDoctor,
    IReadOnlyList<ReportServiceSummary> BookingsByService,
    decimal? CancellationRate,
    decimal? NoShowRate,
    decimal? UtilisationRate);

public sealed record ReportStatusCount(BookingStatus Status, int Count);

public sealed record ReportDoctorSummary(
    Guid DoctorId,
    string DoctorName,
    int TotalBookings,
    decimal? UtilisationRate);

public sealed record ReportServiceSummary(
    Guid ServiceId,
    string ServiceName,
    int TotalBookings);
