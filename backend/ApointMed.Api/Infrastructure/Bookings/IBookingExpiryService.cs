namespace ApointMed.Api.Infrastructure.Bookings;

public interface IBookingExpiryService
{
    Task<int> ExpirePendingAsync(CancellationToken cancellationToken);
}
