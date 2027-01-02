using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class ServiceResourceTypeConfiguration : IEntityTypeConfiguration<ServiceResourceType>
{
    public void Configure(EntityTypeBuilder<ServiceResourceType> builder)
    {
        builder.ToTable("ServiceResourceTypes");
        builder.HasKey(requirement => new { requirement.ServiceId, requirement.ResourceTypeId });

        builder.HasOne(requirement => requirement.Service)
            .WithMany(service => service.RequiredResourceTypes)
            .HasForeignKey(requirement => requirement.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(requirement => requirement.ResourceType)
            .WithMany(resourceType => resourceType.Services)
            .HasForeignKey(requirement => requirement.ResourceTypeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
