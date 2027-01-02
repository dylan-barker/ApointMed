using AppointMed.Api.Domain;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Persistence;

public sealed class AppDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
{
    private readonly TimeProvider _timeProvider;

    public AppDbContext(DbContextOptions<AppDbContext> options, TimeProvider? timeProvider = null)
        : base(options)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<BlockedPeriod> BlockedPeriods => Set<BlockedPeriod>();

    public DbSet<Booking> Bookings => Set<Booking>();

    public DbSet<BookingPolicy> BookingPolicies => Set<BookingPolicy>();

    public DbSet<BookingResource> BookingResources => Set<BookingResource>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<DoctorService> DoctorServices => Set<DoctorService>();

    public DbSet<DoctorSpecialty> DoctorSpecialties => Set<DoctorSpecialty>();

    public DbSet<Holiday> Holidays => Set<Holiday>();

    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<PrivacyRequest> PrivacyRequests => Set<PrivacyRequest>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Resource> Resources => Set<Resource>();

    public DbSet<ResourceType> ResourceTypes => Set<ResourceType>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<ScheduleException> ScheduleExceptions => Set<ScheduleException>();

    public DbSet<Service> Services => Set<Service>();

    public DbSet<ServiceResourceType> ServiceResourceTypes => Set<ServiceResourceType>();

    public DbSet<Specialty> Specialties => Set<Specialty>();

    public DbSet<WorkingHours> WorkingHours => Set<WorkingHours>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditFields();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditFields();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        foreach (var entityType in builder.Model.GetEntityTypes()
                     .Where(entityType => entityType.ClrType.Assembly == typeof(AppDbContext).Assembly))
        {
            builder.Entity(entityType.ClrType).Property<uint>("xmin").IsRowVersion();
        }

        foreach (var property in builder.Model.GetEntityTypes()
                     .SelectMany(entityType => entityType.GetProperties())
                     .Where(property => property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?)))
        {
            property.SetColumnType("timestamp with time zone");
        }
    }

    private void ApplyAuditFields()
    {
        var utcNow = _timeProvider.GetUtcNow().UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAtUtc == default)
                {
                    entry.Entity.CreatedAtUtc = utcNow;
                }

                entry.Entity.UpdatedAtUtc = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = utcNow;
                entry.Property(nameof(IAuditableEntity.CreatedAtUtc)).IsModified = false;
            }
        }
    }
}
