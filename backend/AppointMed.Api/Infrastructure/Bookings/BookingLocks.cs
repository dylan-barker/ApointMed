using System.Data;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AppointMed.Api.Infrastructure.Bookings;

public sealed class BookingLocks
{
    private readonly AppDbContext _db;

    public BookingLocks(AppDbContext db)
    {
        _db = db;
    }

    public Task<bool> LockCustomerAsync(Guid customerId, CancellationToken cancellationToken) =>
        LockRowAsync("Customers", customerId, cancellationToken);

    public Task<bool> LockDoctorAsync(Guid doctorId, CancellationToken cancellationToken) =>
        LockRowAsync("Doctors", doctorId, cancellationToken);

    public Task<bool> LockBookingAsync(Guid bookingId, CancellationToken cancellationToken) =>
        LockRowAsync("Bookings", bookingId, cancellationToken);

    public async Task LockResourcesAsync(IEnumerable<Guid> resourceIds, CancellationToken cancellationToken)
    {
        foreach (var resourceId in resourceIds.Distinct().OrderBy(id => id))
        {
            await LockRowAsync("Resources", resourceId, cancellationToken);
        }
    }

    private async Task<bool> LockRowAsync(
        string table,
        Guid id,
        CancellationToken cancellationToken)
    {
        var connection = _db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync(cancellationToken);
        }

        await using var command = connection.CreateCommand();
        command.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
        command.CommandText = $"SELECT \"Id\" FROM \"{table}\" WHERE \"Id\" = @id FOR UPDATE";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@id";
        parameter.Value = id;
        command.Parameters.Add(parameter);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var found = false;
        while (await reader.ReadAsync(cancellationToken))
        {
            found = true;
        }

        return found;
    }
}
