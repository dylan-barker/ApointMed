using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("Permissions");
        builder.HasKey(permission => permission.Id);
        builder.Property(permission => permission.Name).HasMaxLength(100).IsRequired();
        builder.Property(permission => permission.Description).HasMaxLength(500).IsRequired();
        builder.HasIndex(permission => permission.Name).IsUnique();
        builder.HasData(SeedData.PermissionSeeds);
        builder.ConfigureAudit();
    }
}
