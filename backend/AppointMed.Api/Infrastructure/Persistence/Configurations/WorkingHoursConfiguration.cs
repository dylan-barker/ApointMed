using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class WorkingHoursConfiguration : IEntityTypeConfiguration<WorkingHours>
{
    public void Configure(EntityTypeBuilder<WorkingHours> builder)
    {
        builder.ToTable("WorkingHours", table =>
        {
            table.HasCheckConstraint("ck_working_hours_time_range", "\"EndTime\" > \"StartTime\"");
            table.HasCheckConstraint(
                "ck_working_hours_day_of_week",
                "\"DayOfWeek\" IN ('Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday')");
        });

        builder.HasKey(workingHours => workingHours.Id);
        builder.Property(workingHours => workingHours.DayOfWeek)
            .HasConversion<string>()
            .HasMaxLength(10)
            .IsRequired();
        builder.Property(workingHours => workingHours.StartTime).IsRequired();
        builder.Property(workingHours => workingHours.EndTime).IsRequired();
        builder.Property(workingHours => workingHours.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(workingHours => new { workingHours.DoctorId, workingHours.DayOfWeek, workingHours.StartTime })
            .IsUnique()
            .HasFilter("\"IsActive\"");

        builder.HasOne(workingHours => workingHours.Doctor)
            .WithMany(doctor => doctor.WorkingHours)
            .HasForeignKey(workingHours => workingHours.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.ConfigureAudit();
    }
}
