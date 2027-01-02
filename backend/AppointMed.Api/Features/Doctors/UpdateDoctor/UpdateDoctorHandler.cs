using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Doctors.UpdateDoctor;

public sealed class UpdateDoctorHandler : IRequestHandler<UpdateDoctorRequest, Result<DoctorProfileResponse>>
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public UpdateDoctorHandler(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<Result<DoctorProfileResponse>> HandleAsync(
        UpdateDoctorRequest request,
        CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors
            .Include(candidate => candidate.User)
            .Include(candidate => candidate.Specialties)
                .ThenInclude(doctorSpecialty => doctorSpecialty.Specialty)
            .Include(candidate => candidate.Services)
                .ThenInclude(doctorService => doctorService.Service)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);

        if (doctor is null)
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var specialtyIds = request.SpecialtyIds.Distinct().ToArray();
        if (specialtyIds.Contains(Guid.Empty))
        {
            return ValidationFailure("specialtyIds", "Specialty identifiers must not be empty.");
        }

        var serviceIds = request.ServiceIds.Distinct().ToArray();
        if (serviceIds.Contains(Guid.Empty))
        {
            return ValidationFailure("serviceIds", "Service identifiers must not be empty.");
        }

        List<Specialty> specialties = specialtyIds.Length == 0
            ? []
            : await _db.Specialties.Where(specialty => specialtyIds.Contains(specialty.Id)).ToListAsync(cancellationToken);
        if (specialties.Count != specialtyIds.Length)
        {
            return ValidationFailure("specialtyIds", "One or more specialties were not found.");
        }

        List<Service> services = serviceIds.Length == 0
            ? []
            : await _db.Services.Where(service => serviceIds.Contains(service.Id)).ToListAsync(cancellationToken);
        if (services.Count != serviceIds.Length)
        {
            return ValidationFailure("serviceIds", "One or more services were not found.");
        }

        var practiceNumber = NormalizeOptional(request.PracticeNumber);
        if (practiceNumber is not null &&
            await _db.Doctors.AnyAsync(
                candidate => candidate.Id != doctor.Id && candidate.PracticeNumber == practiceNumber,
                cancellationToken))
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.Conflict("practice_number_already_exists", "A doctor with this practice number already exists."));
        }

        var user = doctor.User;
        var email = request.Email.Trim();

        var existingByEmail = await _userManager.FindByEmailAsync(email);
        if (existingByEmail is not null && existingByEmail.Id != user.Id)
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var existingByUserName = await _userManager.FindByNameAsync(email);
        if (existingByUserName is not null && existingByUserName.Id != user.Id)
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = email;
            user.UserName = email;
            user.NormalizedEmail = _userManager.NormalizeEmail(email);
            user.NormalizedUserName = _userManager.NormalizeName(email);
            user.EmailConfirmed = false;
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = NormalizeOptional(request.PhoneNumber);
        user.IsActive = request.IsActive;

        doctor.PracticeNumber = practiceNumber;
        doctor.Bio = NormalizeOptional(request.Bio);
        doctor.Capacity = request.Capacity;
        doctor.IsActive = request.IsActive;

        var desiredSpecialtyIds = specialtyIds.ToHashSet();
        foreach (var existing in doctor.Specialties
                     .Where(doctorSpecialty => !desiredSpecialtyIds.Contains(doctorSpecialty.SpecialtyId))
                     .ToArray())
        {
            doctor.Specialties.Remove(existing);
        }

        foreach (var specialty in specialties.Where(specialty =>
                     doctor.Specialties.All(doctorSpecialty => doctorSpecialty.SpecialtyId != specialty.Id)))
        {
            doctor.Specialties.Add(new DoctorSpecialty
            {
                DoctorId = doctor.Id,
                SpecialtyId = specialty.Id,
                Specialty = specialty,
            });
        }

        var desiredServiceIds = serviceIds.ToHashSet();
        foreach (var existing in doctor.Services
                     .Where(doctorService => !desiredServiceIds.Contains(doctorService.ServiceId))
                     .ToArray())
        {
            doctor.Services.Remove(existing);
        }

        foreach (var service in services.Where(service =>
                     doctor.Services.All(doctorService => doctorService.ServiceId != service.Id)))
        {
            doctor.Services.Add(new DoctorService
            {
                DoctorId = doctor.Id,
                ServiceId = service.Id,
                Service = service,
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<DoctorProfileResponse>.Success(DoctorResponseFactory.ToProfile(doctor));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Result<DoctorProfileResponse> ValidationFailure(string field, string message) =>
        Result<DoctorProfileResponse>.Failure(
            Error.Validation(
                ValidationErrorCodes.ValidationFailed,
                "One or more validation errors occurred.",
                new Dictionary<string, string[]> { [field] = [message] }));

}
