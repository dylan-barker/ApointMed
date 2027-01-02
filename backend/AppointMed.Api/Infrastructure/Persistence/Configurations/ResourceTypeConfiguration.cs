using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class ResourceTypeConfiguration : IEntityTypeConfiguration<ResourceType>
{
    public void Configure(EntityTypeBuilder<ResourceType> builder)
    {
        builder.ToTable("ResourceTypes");
        builder.HasKey(resourceType => resourceType.Id);
        builder.Property(resourceType => resourceType.Name).HasMaxLength(100).IsRequired();
        builder.Property(resourceType => resourceType.Description).HasMaxLength(500);
        builder.Property(resourceType => resourceType.IsActive).HasDefaultValue(true).IsRequired();
        builder.HasIndex(resourceType => resourceType.Name).IsUnique();
        builder.ConfigureAudit();
    }
}
