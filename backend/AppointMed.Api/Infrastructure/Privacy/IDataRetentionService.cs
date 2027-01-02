namespace AppointMed.Api.Infrastructure.Privacy;

public interface IDataRetentionService
{
    Task<DataRetentionResult> RetainAsync(CancellationToken cancellationToken);
}
