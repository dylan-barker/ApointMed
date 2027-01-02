using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Persistence.Seed;

public static class DevelopmentDataSeeder
{
    private static readonly Guid GeneralPracticeId = Guid.Parse("c1000000-0000-0000-0000-000000000001");
    private static readonly Guid PaediatricsId = Guid.Parse("c1000000-0000-0000-0000-000000000002");
    private static readonly Guid ConsultationRoomTypeId = Guid.Parse("c2000000-0000-0000-0000-000000000001");
    private static readonly Guid UltrasoundTypeId = Guid.Parse("c2000000-0000-0000-0000-000000000002");
    private static readonly Guid RoomOneId = Guid.Parse("c3000000-0000-0000-0000-000000000001");
    private static readonly Guid RoomTwoId = Guid.Parse("c3000000-0000-0000-0000-000000000002");
    private static readonly Guid UltrasoundMachineId = Guid.Parse("c3000000-0000-0000-0000-000000000003");
    private static readonly Guid GeneralConsultationId = Guid.Parse("c4000000-0000-0000-0000-000000000001");
    private static readonly Guid FollowUpConsultationId = Guid.Parse("c4000000-0000-0000-0000-000000000002");
    private static readonly Guid UltrasoundScanId = Guid.Parse("c4000000-0000-0000-0000-000000000003");

    public static async Task<bool> SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<AppDbContext>();
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DevelopmentDataSeeder));

        if (!await db.Specialties.AnyAsync(cancellationToken))
        {
            var generalPractice = new Specialty
            {
                Id = GeneralPracticeId,
                Name = "General Practice",
                Description = "Primary care and routine consultations.",
            };
            var paediatrics = new Specialty
            {
                Id = PaediatricsId,
                Name = "Paediatrics",
                Description = "Healthcare for infants, children and adolescents.",
            };

            var consultationRoomType = new ResourceType
            {
                Id = ConsultationRoomTypeId,
                Name = "Consultation Room",
                Description = "Private room used for patient consultations.",
            };
            var ultrasoundType = new ResourceType
            {
                Id = UltrasoundTypeId,
                Name = "Ultrasound Machine",
                Description = "Diagnostic ultrasound equipment.",
            };

            var roomOne = new Resource
            {
                Id = RoomOneId,
                ResourceTypeId = ConsultationRoomTypeId,
                Name = "Consultation Room 1",
                Capacity = 1,
            };
            var roomTwo = new Resource
            {
                Id = RoomTwoId,
                ResourceTypeId = ConsultationRoomTypeId,
                Name = "Consultation Room 2",
                Capacity = 1,
            };
            var ultrasoundMachine = new Resource
            {
                Id = UltrasoundMachineId,
                ResourceTypeId = UltrasoundTypeId,
                Name = "Ultrasound Machine 1",
                Capacity = 1,
            };

            var generalConsultation = new Service
            {
                Id = GeneralConsultationId,
                Name = "General Consultation",
                Description = "Standard 30-minute consultation with a doctor.",
                DurationMinutes = 30,
                Price = 650m,
            };
            var followUpConsultation = new Service
            {
                Id = FollowUpConsultationId,
                Name = "Follow-up Consultation",
                Description = "Short 15-minute follow-up consultation.",
                DurationMinutes = 15,
                Price = 350m,
            };
            var ultrasoundScan = new Service
            {
                Id = UltrasoundScanId,
                Name = "Ultrasound Scan",
                Description = "45-minute diagnostic ultrasound scan.",
                DurationMinutes = 45,
                Price = 1200m,
            };

            db.AddRange(
                generalPractice,
                paediatrics,
                consultationRoomType,
                ultrasoundType,
                roomOne,
                roomTwo,
                ultrasoundMachine,
                generalConsultation,
                followUpConsultation,
                ultrasoundScan);

            db.AddRange(
                new ServiceResourceType { ServiceId = GeneralConsultationId, ResourceTypeId = ConsultationRoomTypeId },
                new ServiceResourceType { ServiceId = FollowUpConsultationId, ResourceTypeId = ConsultationRoomTypeId },
                new ServiceResourceType { ServiceId = UltrasoundScanId, ResourceTypeId = ConsultationRoomTypeId },
                new ServiceResourceType { ServiceId = UltrasoundScanId, ResourceTypeId = UltrasoundTypeId });

            db.AddRange(
                new Holiday { Date = new DateOnly(2027, 1, 1), Name = "New Year's Day" },
                new Holiday { Date = new DateOnly(2027, 12, 25), Name = "Christmas Day" });

            await db.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Development reference data seeded.");
        }

        var doctorPassword = provider.GetRequiredService<IConfiguration>()["DevelopmentSeed:DoctorPassword"];
        if (string.IsNullOrWhiteSpace(doctorPassword))
        {
            logger.LogInformation(
                "Development doctor accounts were not seeded. Set DevelopmentSeed:DoctorPassword to seed them.");
            return false;
        }

        if (await db.Doctors.AnyAsync(cancellationToken))
        {
            return false;
        }

        var generalPracticeSpecialty = await db.Specialties
            .SingleOrDefaultAsync(specialty => specialty.Name == "General Practice", cancellationToken);
        var paediatricsSpecialty = await db.Specialties
            .SingleOrDefaultAsync(specialty => specialty.Name == "Paediatrics", cancellationToken);
        var generalConsultationService = await db.Services
            .SingleOrDefaultAsync(service => service.Name == "General Consultation", cancellationToken);
        var followUpService = await db.Services
            .SingleOrDefaultAsync(service => service.Name == "Follow-up Consultation", cancellationToken);
        var ultrasoundService = await db.Services
            .SingleOrDefaultAsync(service => service.Name == "Ultrasound Scan", cancellationToken);

        if (generalPracticeSpecialty is null ||
            paediatricsSpecialty is null ||
            generalConsultationService is null ||
            followUpService is null ||
            ultrasoundService is null)
        {
            logger.LogWarning("Development doctor accounts were skipped because reference data is incomplete.");
            return false;
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var firstDoctorUser = await EnsureDoctorUserAsync(
            userManager,
            "naledi.mokoena@appointmed.local",
            "Naledi",
            "Mokoena",
            doctorPassword);
        var secondDoctorUser = await EnsureDoctorUserAsync(
            userManager,
            "thabo.dlamini@appointmed.local",
            "Thabo",
            "Dlamini",
            doctorPassword);

        var firstDoctor = new Doctor
        {
            UserId = firstDoctorUser.Id,
            PracticeNumber = "MP0123456",
            Bio = "General practitioner with an interest in family medicine.",
            Capacity = 1,
        };
        firstDoctor.Specialties.Add(new DoctorSpecialty { DoctorId = firstDoctor.Id, SpecialtyId = generalPracticeSpecialty.Id });
        firstDoctor.Services.Add(new DoctorService { DoctorId = firstDoctor.Id, ServiceId = generalConsultationService.Id });
        firstDoctor.Services.Add(new DoctorService { DoctorId = firstDoctor.Id, ServiceId = followUpService.Id });
        AddWorkingHours(firstDoctor, [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday]);

        var secondDoctor = new Doctor
        {
            UserId = secondDoctorUser.Id,
            PracticeNumber = "MP0654321",
            Bio = "General practitioner offering paediatric and ultrasound services.",
            Capacity = 1,
        };
        secondDoctor.Specialties.Add(new DoctorSpecialty { DoctorId = secondDoctor.Id, SpecialtyId = generalPracticeSpecialty.Id });
        secondDoctor.Specialties.Add(new DoctorSpecialty { DoctorId = secondDoctor.Id, SpecialtyId = paediatricsSpecialty.Id });
        secondDoctor.Services.Add(new DoctorService { DoctorId = secondDoctor.Id, ServiceId = generalConsultationService.Id });
        secondDoctor.Services.Add(new DoctorService { DoctorId = secondDoctor.Id, ServiceId = followUpService.Id });
        secondDoctor.Services.Add(new DoctorService { DoctorId = secondDoctor.Id, ServiceId = ultrasoundService.Id });
        AddWorkingHours(secondDoctor, [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday]);

        var nextWeek = DateOnly.FromDateTime(DateTime.UtcNow.Date.AddDays(7));
        secondDoctor.ScheduleExceptions.Add(new ScheduleException
        {
            DoctorId = secondDoctor.Id,
            Date = nextWeek,
            IsAvailable = false,
            Reason = "Development data: day off.",
        });

        var blockedStart = new DateTime(
            DateTime.UtcNow.Date.AddDays(10).Year,
            DateTime.UtcNow.Date.AddDays(10).Month,
            DateTime.UtcNow.Date.AddDays(10).Day,
            10,
            0,
            0,
            DateTimeKind.Utc);
        firstDoctor.BlockedPeriods.Add(new BlockedPeriod
        {
            DoctorId = firstDoctor.Id,
            StartDateTimeUtc = blockedStart,
            EndDateTimeUtc = blockedStart.AddHours(2),
            Reason = "Development data: clinical training.",
        });

        db.Doctors.AddRange(firstDoctor, secondDoctor);
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Development doctor accounts seeded.");
        return true;
    }

    private static void AddWorkingHours(Doctor doctor, IReadOnlyCollection<DayOfWeek> days)
    {
        foreach (var day in days)
        {
            doctor.WorkingHours.Add(new WorkingHours
            {
                DoctorId = doctor.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(12, 0),
            });
            doctor.WorkingHours.Add(new WorkingHours
            {
                DoctorId = doctor.Id,
                DayOfWeek = day,
                StartTime = new TimeOnly(13, 0),
                EndTime = new TimeOnly(16, 0),
            });
        }
    }

    private static async Task<ApplicationUser> EnsureDoctorUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string firstName,
        string lastName,
        string password)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                IsActive = true,
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "A development doctor account could not be created: " +
                    string.Join("; ", createResult.Errors.Select(error => $"{error.Code}: {error.Description}")));
            }
        }

        var roleName = Role.Doctor.ToString();
        if (!await userManager.IsInRoleAsync(user, roleName))
        {
            var roleResult = await userManager.AddToRoleAsync(user, roleName);
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "The development doctor role could not be assigned: " +
                    string.Join("; ", roleResult.Errors.Select(error => $"{error.Code}: {error.Description}")));
            }
        }

        return user;
    }
}
