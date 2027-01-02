using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class DoctorSpecialtyConfiguration : IEntityTypeConfiguration<DoctorSpecialty>
{
    public void Configure(EntityTypeBuilder<DoctorSpecialty> builder)
    {
        builder.ToTable("DoctorSpecialties");
        builder.HasKey(doctorSpecialty => new { doctorSpecialty.DoctorId, doctorSpecialty.SpecialtyId });

        builder.HasOne(doctorSpecialty => doctorSpecialty.Doctor)
            .WithMany(doctor => doctor.Specialties)
            .HasForeignKey(doctorSpecialty => doctorSpecialty.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(doctorSpecialty => doctorSpecialty.Specialty)
            .WithMany(specialty => specialty.Doctors)
            .HasForeignKey(doctorSpecialty => doctorSpecialty.SpecialtyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
