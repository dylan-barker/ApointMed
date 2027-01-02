using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class DoctorConfiguration : IEntityTypeConfiguration<Doctor>
{
    public void Configure(EntityTypeBuilder<Doctor> builder)
    {
        builder.ToTable("Doctors", table =>
        {
            table.HasCheckConstraint("ck_doctors_capacity_positive", "\"Capacity\" > 0");
        });

        builder.HasKey(doctor => doctor.Id);
        builder.Property(doctor => doctor.PracticeNumber).HasMaxLength(50);
        builder.Property(doctor => doctor.Bio).HasMaxLength(2000);
        builder.Property(doctor => doctor.Capacity).HasDefaultValue(1).IsRequired();
        builder.Property(doctor => doctor.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(doctor => doctor.UserId).IsUnique();
        builder.HasIndex(doctor => doctor.PracticeNumber)
            .IsUnique()
            .HasFilter("\"PracticeNumber\" IS NOT NULL");

        builder.HasOne(doctor => doctor.User)
            .WithOne(user => user.Doctor)
            .HasForeignKey<Doctor>(doctor => doctor.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ConfigureAudit();
    }
}
