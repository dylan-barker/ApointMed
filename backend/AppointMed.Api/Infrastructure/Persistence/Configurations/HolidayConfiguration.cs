using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class HolidayConfiguration : IEntityTypeConfiguration<Holiday>
{
    public void Configure(EntityTypeBuilder<Holiday> builder)
    {
        builder.ToTable("Holidays");
        builder.HasKey(holiday => holiday.Id);
        builder.Property(holiday => holiday.Date).IsRequired();
        builder.Property(holiday => holiday.Name).HasMaxLength(150).IsRequired();
        builder.Property(holiday => holiday.IsActive).HasDefaultValue(true).IsRequired();
        builder.HasIndex(holiday => holiday.Date).IsUnique();
        builder.ConfigureAudit();
    }
}
