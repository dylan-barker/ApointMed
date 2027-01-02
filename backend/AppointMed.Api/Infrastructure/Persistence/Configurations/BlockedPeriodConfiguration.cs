using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class BlockedPeriodConfiguration : IEntityTypeConfiguration<BlockedPeriod>
{
    public void Configure(EntityTypeBuilder<BlockedPeriod> builder)
    {
        builder.ToTable("BlockedPeriods", table =>
        {
            table.HasCheckConstraint(
                "ck_blocked_periods_time_range",
                "\"EndDateTimeUtc\" > \"StartDateTimeUtc\"");
        });

        builder.HasKey(blockedPeriod => blockedPeriod.Id);
        builder.Property(blockedPeriod => blockedPeriod.Reason).HasMaxLength(500).IsRequired();
        builder.Property(blockedPeriod => blockedPeriod.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(blockedPeriod => new { blockedPeriod.DoctorId, blockedPeriod.StartDateTimeUtc });

        builder.HasOne(blockedPeriod => blockedPeriod.Doctor)
            .WithMany(doctor => doctor.BlockedPeriods)
            .HasForeignKey(blockedPeriod => blockedPeriod.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ConfigureAudit();
    }
}
