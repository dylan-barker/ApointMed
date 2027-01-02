using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings", table =>
        {
            table.HasCheckConstraint("ck_bookings_time_range", "\"EndDateTimeUtc\" > \"StartDateTimeUtc\"");
            table.HasCheckConstraint("ck_bookings_price_non_negative", "\"PriceAtBooking\" >= 0");
            table.HasCheckConstraint("ck_bookings_doctor_capacity_unit_positive", "\"DoctorCapacityUnit\" >= 1");
            table.HasCheckConstraint(
                "ck_bookings_status_valid",
                "\"Status\" IN ('Pending', 'Confirmed', 'Cancelled', 'Completed', 'NoShow')");
            table.HasCheckConstraint(
                "ck_bookings_cancellation_reason_valid",
                "\"CancellationReason\" IS NULL OR \"CancellationReason\" IN " +
                "('PatientRequest', 'DoctorRequest', 'AdministratorRequest', 'Expired', 'Other')");
            table.HasCheckConstraint(
                "ck_bookings_cancellation_consistent",
                "(\"Status\" = 'Cancelled' AND \"CancellationReason\" IS NOT NULL AND \"CancelledAtUtc\" IS NOT NULL) OR " +
                "(\"Status\" <> 'Cancelled' AND \"CancellationReason\" IS NULL AND \"CancelledAtUtc\" IS NULL)");
            table.HasCheckConstraint(
                "ck_bookings_pending_expiry",
                "(\"Status\" <> 'Pending' OR \"PendingExpiresAtUtc\" IS NOT NULL) AND " +
                "(\"PendingExpiresAtUtc\" IS NULL OR \"PendingExpiresAtUtc\" <= \"StartDateTimeUtc\")");
        });

        builder.HasKey(booking => booking.Id);
        builder.Property(booking => booking.Notes).HasMaxLength(2000);
        builder.Property(booking => booking.PriceAtBooking).HasPrecision(10, 2).IsRequired();
        builder.Property(booking => booking.DoctorCapacityUnit).HasDefaultValue(1).IsRequired();
        builder.Property(booking => booking.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(booking => booking.CancellationReason)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasIndex(booking => new { booking.DoctorId, booking.StartDateTimeUtc });
        builder.HasIndex(booking => new { booking.CustomerId, booking.StartDateTimeUtc });
        builder.HasIndex(booking => new { booking.ServiceId, booking.StartDateTimeUtc });
        builder.HasIndex(booking => new { booking.Status, booking.PendingExpiresAtUtc });

        builder.HasOne(booking => booking.Customer)
            .WithMany(customer => customer.Bookings)
            .HasForeignKey(booking => booking.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(booking => booking.Doctor)
            .WithMany(doctor => doctor.Bookings)
            .HasForeignKey(booking => booking.DoctorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(booking => booking.Service)
            .WithMany(service => service.Bookings)
            .HasForeignKey(booking => booking.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAudit();
    }
}
