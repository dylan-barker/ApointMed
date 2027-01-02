using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Doctors.CreateDoctor;

public sealed class CreateDoctorHandler : IRequestHandler<CreateDoctorRequest, Result<DoctorProfileResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly ILogger<CreateDoctorHandler> _logger;

    public CreateDoctorHandler(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        ILogger<CreateDoctorHandler> logger)
    {
        _userManager = userManager;
        _db = db;
        _logger = logger;
    }

    public async Task<Result<DoctorProfileResponse>> HandleAsync(
        CreateDoctorRequest request,
        CancellationToken cancellationToken)
    {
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
            await _db.Doctors.AnyAsync(doctor => doctor.PracticeNumber == practiceNumber, cancellationToken))
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.Conflict("practice_number_already_exists", "A doctor with this practice number already exists."));
        }

        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = NormalizeOptional(request.PhoneNumber),
            IsActive = true,
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return MapFailure(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, Role.Doctor.ToString());
        if (!roleResult.Succeeded)
        {
            return MapFailure(roleResult);
        }

        var doctor = new Doctor
        {
            UserId = user.Id,
            User = user,
            PracticeNumber = practiceNumber,
            Bio = NormalizeOptional(request.Bio),
            Capacity = request.Capacity,
            IsActive = true,
        };

        foreach (var specialty in specialties)
        {
            doctor.Specialties.Add(new DoctorSpecialty
            {
                DoctorId = doctor.Id,
                SpecialtyId = specialty.Id,
                Specialty = specialty,
            });
        }

        foreach (var service in services)
        {
            doctor.Services.Add(new DoctorService
            {
                DoctorId = doctor.Id,
                ServiceId = service.Id,
                Service = service,
            });
        }

        _db.Doctors.Add(doctor);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Doctor account created. DoctorId: {DoctorId}", doctor.Id);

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

    private static Result<DoctorProfileResponse> MapFailure(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return Result<DoctorProfileResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var errors = result.Errors
            .GroupBy(error => FieldFor(error.Code))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).Distinct().ToArray());

        return Result<DoctorProfileResponse>.Failure(
            Error.Validation(
                ValidationErrorCodes.ValidationFailed,
                "One or more validation errors occurred.",
                errors));
    }

    private static string FieldFor(string code)
    {
        if (code.StartsWith("Password", StringComparison.Ordinal))
        {
            return "password";
        }

        if (code.Contains("Email", StringComparison.Ordinal) || code.Contains("UserName", StringComparison.Ordinal))
        {
            return "email";
        }

        return "request";
    }
}
