using System.Diagnostics.Metrics;

namespace AppointMed.Api.Infrastructure.Observability;

public static class AppMetrics
{
    public const string MeterName = "AppointMed";

    private static readonly Meter Meter = new(MeterName);

    public static readonly Counter<long> BackgroundJobRuns = Meter.CreateCounter<long>(
        "appointmed.background_jobs.runs",
        description: "Completed background job runs by job name and outcome.");

    public static void RecordBackgroundJob(string job, bool succeeded)
    {
        BackgroundJobRuns.Add(
            1,
            new KeyValuePair<string, object?>("job", job),
            new KeyValuePair<string, object?>("outcome", succeeded ? "success" : "failure"));
    }
}
