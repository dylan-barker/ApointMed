using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class ScheduleExceptionConfiguration : IEntityTypeConfiguration<ScheduleException>
{
    public void Configure(EntityTypeBuilder<ScheduleException> builder)
    {
        builder.ToTable("ScheduleExceptions", table =>
        {
            table.HasCheckConstraint(
                "ck_schedule_exceptions_availability_shape",
                "(\"IsAvailable\" AND \"StartTime\" IS NOT NULL AND \"EndTime\" IS NOT NULL AND \"EndTime\" > \"StartTime\") OR " +
                "(NOT \"IsAvailable\" AND \"StartTime\" IS NULL AND \"EndTime\" IS NULL)");
        });

        builder.HasKey(scheduleException => scheduleException.Id);
        builder.Property(scheduleException => scheduleException.Date).IsRequired();
        builder.Property(scheduleException => scheduleException.IsAvailable).IsRequired();
        builder.Property(scheduleException => scheduleException.Reason).HasMaxLength(500);

        builder.HasIndex(scheduleException => new { scheduleException.DoctorId, scheduleException.Date }).IsUnique();

        builder.HasOne(scheduleException => scheduleException.Doctor)
            .WithMany(doctor => doctor.ScheduleExceptions)
            .HasForeignKey(scheduleException => scheduleException.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ConfigureAudit();
    }
}
