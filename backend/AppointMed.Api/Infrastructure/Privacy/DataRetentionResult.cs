namespace AppointMed.Api.Infrastructure.Privacy;

public sealed record DataRetentionResult(
    int DeletedRefreshTokens,
    int DeletedIdempotencyRecords);
