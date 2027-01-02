using AppointMed.Api.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointMed.Api.Infrastructure.Persistence.Configurations;

public sealed class DoctorServiceConfiguration : IEntityTypeConfiguration<DoctorService>
{
    public void Configure(EntityTypeBuilder<DoctorService> builder)
    {
        builder.ToTable("DoctorServices");
        builder.HasKey(doctorService => new { doctorService.DoctorId, doctorService.ServiceId });

        builder.HasOne(doctorService => doctorService.Doctor)
            .WithMany(doctor => doctor.Services)
            .HasForeignKey(doctorService => doctorService.DoctorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(doctorService => doctorService.Service)
            .WithMany(service => service.Doctors)
            .HasForeignKey(doctorService => doctorService.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
