using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class BookingResourceConfiguration : IEntityTypeConfiguration<BookingResource>
{
    public void Configure(EntityTypeBuilder<BookingResource> builder)
    {
        builder.ToTable("BookingResources", table =>
        {
            table.HasCheckConstraint(
                "ck_booking_resources_time_range",
                "\"EndDateTimeUtc\" > \"StartDateTimeUtc\"");
            table.HasCheckConstraint("ck_booking_resources_capacity_unit_positive", "\"CapacityUnit\" >= 1");
        });

        builder.HasKey(bookingResource => new
        {
            bookingResource.BookingId,
            bookingResource.ResourceId,
            bookingResource.CapacityUnit,
        });

        builder.HasIndex(bookingResource => new { bookingResource.ResourceId, bookingResource.StartDateTimeUtc });

        builder.HasOne(bookingResource => bookingResource.Booking)
            .WithMany(booking => booking.Resources)
            .HasForeignKey(bookingResource => bookingResource.BookingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(bookingResource => bookingResource.Resource)
            .WithMany(resource => resource.BookingResources)
            .HasForeignKey(bookingResource => bookingResource.ResourceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
