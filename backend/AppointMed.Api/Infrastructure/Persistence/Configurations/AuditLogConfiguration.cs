using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLogs");
        builder.HasKey(auditLog => auditLog.Id);
        builder.Property(auditLog => auditLog.Action).HasMaxLength(100).IsRequired();
        builder.Property(auditLog => auditLog.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(auditLog => auditLog.EntityId).HasMaxLength(100).IsRequired();
        builder.Property(auditLog => auditLog.OldValues).HasColumnType("jsonb");
        builder.Property(auditLog => auditLog.NewValues).HasColumnType("jsonb");
        builder.Property(auditLog => auditLog.CorrelationId).HasMaxLength(100);
        builder.Property(auditLog => auditLog.IpAddress).HasMaxLength(45);

        builder.HasIndex(auditLog => new { auditLog.EntityName, auditLog.EntityId });
        builder.HasIndex(auditLog => auditLog.CreatedAtUtc);

        builder.HasOne(auditLog => auditLog.User)
            .WithMany()
            .HasForeignKey(auditLog => auditLog.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.ConfigureAudit();
    }
}
