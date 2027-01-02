using AppointMed.Api.Infrastructure.Observability;
using AppointMed.Api.Infrastructure.Privacy;

namespace AppointMed.Api.Features.Privacy.Retention;

public sealed class DataRetentionWorker : BackgroundService
{
    private const string JobName = "data_retention";
    // shortcut: daily sweep leaves up to 24h of expired rows; shorten if legal retention tightens.
    private static readonly TimeSpan SweepInterval = TimeSpan.FromHours(24);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DataRetentionWorker> _logger;

    public DataRetentionWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<DataRetentionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await SweepAsync(stoppingToken);
        using var timer = new PeriodicTimer(SweepInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await SweepAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var retention = scope.ServiceProvider.GetRequiredService<IDataRetentionService>();
            var result = await retention.RetainAsync(cancellationToken);
            AppMetrics.RecordBackgroundJob(JobName, succeeded: true);

            if (result.DeletedRefreshTokens > 0 || result.DeletedIdempotencyRecords > 0)
            {
                _logger.LogInformation(
                    "Data retention removed {DeletedRefreshTokens} expired refresh tokens and " +
                    "{DeletedIdempotencyRecords} expired idempotency records.",
                    result.DeletedRefreshTokens,
                    result.DeletedIdempotencyRecords);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            AppMetrics.RecordBackgroundJob(JobName, succeeded: false);
            _logger.LogError(exception, "Data retention sweep failed.");
        }
    }
}
