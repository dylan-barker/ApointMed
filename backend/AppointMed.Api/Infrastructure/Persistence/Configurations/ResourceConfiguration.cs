using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class ResourceConfiguration : IEntityTypeConfiguration<Resource>
{
    public void Configure(EntityTypeBuilder<Resource> builder)
    {
        builder.ToTable("Resources", table =>
        {
            table.HasCheckConstraint("ck_resources_capacity_positive", "\"Capacity\" > 0");
        });

        builder.HasKey(resource => resource.Id);
        builder.Property(resource => resource.Name).HasMaxLength(150).IsRequired();
        builder.Property(resource => resource.Capacity).HasDefaultValue(1).IsRequired();
        builder.Property(resource => resource.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(resource => new { resource.ResourceTypeId, resource.Name }).IsUnique();

        builder.HasOne(resource => resource.ResourceType)
            .WithMany(resourceType => resourceType.Resources)
            .HasForeignKey(resource => resource.ResourceTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAudit();
    }
}
