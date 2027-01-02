using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class BookingPolicyConfiguration : IEntityTypeConfiguration<BookingPolicy>
{
    public void Configure(EntityTypeBuilder<BookingPolicy> builder)
    {
        builder.ToTable("BookingPolicies", table =>
        {
            table.HasCheckConstraint("ck_booking_policies_singleton", $"\"Id\" = {BookingPolicy.SingletonId}");
            table.HasCheckConstraint("ck_booking_policies_positive_values",
                "\"PendingHoldHours\" > 0 AND \"PendingExpiryBeforeAppointmentMinutes\" > 0 AND " +
                "\"PatientCancellationCutoffHours\" > 0 AND \"MinimumBookingNoticeMinutes\" > 0 AND " +
                "\"BookingWindowDays\" > 0 AND \"SlotIntervalMinutes\" > 0");
            table.HasCheckConstraint("ck_booking_policies_time_zone_not_blank", "length(btrim(\"ClinicTimeZoneId\")) > 0");
        });

        builder.HasKey(policy => policy.Id);
        builder.Property(policy => policy.Id).ValueGeneratedNever();
        builder.Property(policy => policy.ClinicTimeZoneId).HasMaxLength(100).IsRequired();
        builder.ConfigureAudit();

        builder.HasData(new BookingPolicy
        {
            Id = BookingPolicy.SingletonId,
            ClinicTimeZoneId = "Africa/Johannesburg",
            PendingHoldHours = 24,
            PendingExpiryBeforeAppointmentMinutes = 120,
            PatientCancellationCutoffHours = 24,
            MinimumBookingNoticeMinutes = 120,
            BookingWindowDays = 60,
            SlotIntervalMinutes = 15,
            CreatedAtUtc = SeedData.SeededAtUtc,
            UpdatedAtUtc = SeedData.SeededAtUtc,
        });
    }
}
