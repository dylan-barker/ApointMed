using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class SpecialtyConfiguration : IEntityTypeConfiguration<Specialty>
{
    public void Configure(EntityTypeBuilder<Specialty> builder)
    {
        builder.ToTable("Specialties");
        builder.HasKey(specialty => specialty.Id);
        builder.Property(specialty => specialty.Name).HasMaxLength(100).IsRequired();
        builder.Property(specialty => specialty.Description).HasMaxLength(500);
        builder.Property(specialty => specialty.IsActive).HasDefaultValue(true).IsRequired();
        builder.HasIndex(specialty => specialty.Name).IsUnique();
        builder.ConfigureAudit();
    }
}
