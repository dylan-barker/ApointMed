using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Persistence;
using Npgsql;

namespace AppointMed.Api.Infrastructure.Bookings;

public sealed class BookingTransactionRunner
{
    private const int MaxAttempts = 5;
    private const string IdempotencyIndexName = "IX_IdempotencyRecords_UserId_Endpoint_IdempotencyKey";

    private readonly AppDbContext _db;

    public BookingTransactionRunner(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<T>> ExecuteAsync<T>(
        Func<CancellationToken, Task<Result<T>>> operation,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception exception) when (FindPostgresException(exception) is { } postgresException)
            {
                if (postgresException.SqlState == PostgresErrorCodes.ExclusionViolation)
                {
                    _db.ChangeTracker.Clear();
                    return Result<T>.Failure(BookingErrors.SlotUnavailable);
                }

                if (!IsRetryable(postgresException) || attempt >= MaxAttempts)
                {
                    throw;
                }

                _db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(20 * attempt), cancellationToken);
            }
        }
    }

    private static bool IsRetryable(PostgresException exception) =>
        exception.SqlState is PostgresErrorCodes.DeadlockDetected or PostgresErrorCodes.SerializationFailure ||
        (exception.SqlState == PostgresErrorCodes.UniqueViolation &&
         string.Equals(exception.ConstraintName, IdempotencyIndexName, StringComparison.Ordinal));

    private static PostgresException? FindPostgresException(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgresException)
            {
                return postgresException;
            }
        }

        return null;
    }
}
