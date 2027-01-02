using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;

namespace AppointMed.Tests.Integration;

public class MigrationTests : DatabaseTestBase
{
    public MigrationTests(PostgresFixture postgres)
        : base(postgres)
    {
    }

    [Fact]
    public async Task Migrations_ApplyToAnEmptyDatabase()
    {
        await using var db = CreateContext();

        var pending = await db.Database.GetPendingMigrationsAsync();
        var applied = await db.Database.GetAppliedMigrationsAsync();

        Assert.Empty(pending);
        Assert.Contains(applied, migration => migration.EndsWith("_InitialCreate", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Migration_InstallsBtreeGistAndExclusionConstraints()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using (var extensionCommand = new NpgsqlCommand(
                         "SELECT EXISTS (SELECT 1 FROM pg_extension WHERE extname = 'btree_gist')",
                         connection))
        {
            Assert.Equal(true, await extensionCommand.ExecuteScalarAsync());
        }

        await using (var constraintCommand = new NpgsqlCommand(
                         """
                         SELECT conname
                         FROM pg_constraint
                         WHERE contype = 'x'
                           AND conname IN (
                               'ex_bookings_doctor_capacity_active',
                               'ex_bookings_customer_active',
                               'ex_booking_resources_resource_capacity')
                         ORDER BY conname
                         """,
                         connection))
        await using (var reader = await constraintCommand.ExecuteReaderAsync())
        {
            var names = new List<string>();
            while (await reader.ReadAsync())
            {
                names.Add(reader.GetString(0));
            }

            Assert.Equal(
                [
                    "ex_booking_resources_resource_capacity",
                    "ex_bookings_customer_active",
                    "ex_bookings_doctor_capacity_active",
                ],
                names);
        }
    }

    [Fact]
    public async Task Migration_SeedsRolesPermissionsAndDefaultBookingPolicy()
    {
        await using var db = CreateContext();

        var roleNames = await db.Roles.Select(role => role.Name!).OrderBy(name => name).ToArrayAsync();
        Assert.Equal(["Administrator", "Doctor", "Patient"], roleNames);

        var permissions = await db.Permissions.Select(permission => permission.Name).ToArrayAsync();
        Assert.Equal(21, permissions.Length);
        Assert.Contains(Permissions.UsersManage, permissions);
        Assert.Contains(Permissions.PrivacyManage, permissions);

        var adminPermissionCount = await db.RolePermissions
            .CountAsync(rolePermission => rolePermission.RoleId == SeedData.AdministratorRoleId);
        var patientPermissionCount = await db.RolePermissions
            .CountAsync(rolePermission => rolePermission.RoleId == SeedData.PatientRoleId);
        var doctorPermissionCount = await db.RolePermissions
            .CountAsync(rolePermission => rolePermission.RoleId == SeedData.DoctorRoleId);

        Assert.Equal(15, adminPermissionCount);
        Assert.Equal(5, patientPermissionCount);
        Assert.Equal(4, doctorPermissionCount);

        var policy = await db.BookingPolicies.SingleAsync();
        Assert.Equal(BookingPolicy.SingletonId, policy.Id);
        Assert.Equal("Africa/Johannesburg", policy.ClinicTimeZoneId);
        Assert.Equal(24, policy.PendingHoldHours);
        Assert.Equal(120, policy.PendingExpiryBeforeAppointmentMinutes);
        Assert.Equal(24, policy.PatientCancellationCutoffHours);
        Assert.Equal(120, policy.MinimumBookingNoticeMinutes);
        Assert.Equal(60, policy.BookingWindowDays);
        Assert.Equal(15, policy.SlotIntervalMinutes);
        Assert.True(TimeZoneInfo.TryFindSystemTimeZoneById(policy.ClinicTimeZoneId, out _));
    }

    [Fact]
    public async Task Schema_UsesTimestamptzForEveryInstantColumn()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            SELECT table_name, column_name, data_type
            FROM information_schema.columns
            WHERE table_schema = 'public'
              AND (column_name LIKE '%Utc' OR column_name LIKE 'StartDateTime%' OR column_name LIKE 'EndDateTime%')
            ORDER BY table_name, column_name
            """,
            connection);
        await using var reader = await command.ExecuteReaderAsync();

        var wrongColumns = new List<string>();
        var instantColumnCount = 0;
        while (await reader.ReadAsync())
        {
            instantColumnCount++;
            var dataType = reader.GetString(2);
            if (!string.Equals(dataType, "timestamp with time zone", StringComparison.Ordinal))
            {
                wrongColumns.Add($"{reader.GetString(0)}.{reader.GetString(1)} ({dataType})");
            }
        }

        Assert.True(instantColumnCount > 20);
        Assert.Empty(wrongColumns);
    }
}
