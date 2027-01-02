using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class PrivacyRequestConfiguration : IEntityTypeConfiguration<PrivacyRequest>
{
    public void Configure(EntityTypeBuilder<PrivacyRequest> builder)
    {
        builder.ToTable("PrivacyRequests", table =>
        {
            table.HasCheckConstraint(
                "ck_privacy_requests_type_valid",
                "\"Type\" IN ('Access', 'Deletion')");
            table.HasCheckConstraint(
                "ck_privacy_requests_status_valid",
                "\"Status\" IN ('Received', 'Completed', 'Rejected')");
            table.HasCheckConstraint(
                "ck_privacy_requests_resolution_consistent",
                "(\"Status\" = 'Received' AND \"ResolvedAtUtc\" IS NULL) OR " +
                "(\"Status\" IN ('Completed', 'Rejected') AND \"ResolvedAtUtc\" IS NOT NULL)");
        });

        builder.HasKey(request => request.Id);
        builder.Property(request => request.Type)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(request => request.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();
        builder.Property(request => request.Resolution).HasMaxLength(2000);

        builder.HasIndex(request => new { request.UserId, request.CreatedAtUtc });
        builder.HasIndex(request => new { request.Status, request.CreatedAtUtc });
        builder.HasIndex(request => new { request.UserId, request.Type })
            .IsUnique()
            .HasFilter("\"Status\" = 'Received'");

        builder.HasOne(request => request.User)
            .WithMany()
            .HasForeignKey(request => request.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAudit();
    }
}
