using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Privacy;

public sealed class DataRetentionService : IDataRetentionService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;

    public DataRetentionService(AppDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<DataRetentionResult> RetainAsync(CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var deletedRefreshTokens = await _db.RefreshTokens
            .Where(token => token.ExpiresAtUtc <= nowUtc)
            .ExecuteDeleteAsync(cancellationToken);
        var deletedIdempotencyRecords = await _db.IdempotencyRecords
            .Where(record => record.ExpiresAtUtc <= nowUtc)
            .ExecuteDeleteAsync(cancellationToken);

        return new DataRetentionResult(deletedRefreshTokens, deletedIdempotencyRecords);
    }
}
