using ApointMed.Api.Infrastructure.Bookings;

namespace ApointMed.Api.Features.Bookings.ExpirePendingBookings;

public sealed class ExpirePendingBookingsWorker : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpirePendingBookingsWorker> _logger;

    public ExpirePendingBookingsWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<ExpirePendingBookingsWorker> logger)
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
            var expiryService = scope.ServiceProvider.GetRequiredService<IBookingExpiryService>();
            await expiryService.ExpirePendingAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Pending booking expiry sweep failed.");
        }
    }
}
