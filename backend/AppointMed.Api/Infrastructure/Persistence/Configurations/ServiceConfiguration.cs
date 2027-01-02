using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Services", table =>
        {
            table.HasCheckConstraint("ck_services_duration_positive", "\"DurationMinutes\" > 0");
            table.HasCheckConstraint("ck_services_price_non_negative", "\"Price\" >= 0");
        });

        builder.HasKey(service => service.Id);
        builder.Property(service => service.Name).HasMaxLength(150).IsRequired();
        builder.Property(service => service.Description).HasMaxLength(1000);
        builder.Property(service => service.DurationMinutes).IsRequired();
        builder.Property(service => service.Price).HasPrecision(10, 2).IsRequired();
        builder.Property(service => service.IsActive).HasDefaultValue(true).IsRequired();
        builder.HasIndex(service => service.Name).IsUnique();
        builder.ConfigureAudit();
    }
}
