using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Services.UpdateService;

public sealed class UpdateServiceHandler : IRequestHandler<UpdateServiceRequest, Result<ServiceResponse>>
{
    private readonly AppDbContext _db;

    public UpdateServiceHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ServiceResponse>> HandleAsync(
        UpdateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var service = await _db.Services
            .Include(candidate => candidate.RequiredResourceTypes)
                .ThenInclude(requirement => requirement.ResourceType)
            .Include(candidate => candidate.Doctors)
                .ThenInclude(doctorService => doctorService.Doctor)
                    .ThenInclude(doctor => doctor!.User)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);

        if (service is null)
        {
            return Result<ServiceResponse>.Failure(
                Error.NotFound("service_not_found", "Service was not found."));
        }

        var name = request.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (await _db.Services.AnyAsync(
                candidate => candidate.Id != service.Id && candidate.Name.ToLower() == normalized,
                cancellationToken))
        {
            return Result<ServiceResponse>.Failure(
                Error.Conflict("service_already_exists", "A service with this name already exists."));
        }

        var resourceTypeIds = request.RequiredResourceTypeIds.Distinct().ToArray();
        if (resourceTypeIds.Contains(Guid.Empty))
        {
            return ValidationFailure("requiredResourceTypeIds", "Resource type identifiers must not be empty.");
        }

        var resourceTypes = resourceTypeIds.Length == 0
            ? []
            : await _db.ResourceTypes
                .Where(resourceType => resourceTypeIds.Contains(resourceType.Id))
                .ToListAsync(cancellationToken);
        if (resourceTypes.Count != resourceTypeIds.Length)
        {
            return ValidationFailure("requiredResourceTypeIds", "One or more resource types were not found.");
        }

        var doctorIds = request.DoctorIds.Distinct().ToArray();
        if (doctorIds.Contains(Guid.Empty))
        {
            return ValidationFailure("doctorIds", "Doctor identifiers must not be empty.");
        }

        var doctors = doctorIds.Length == 0
            ? []
            : await _db.Doctors
                .Include(doctor => doctor.User)
                .Where(doctor => doctorIds.Contains(doctor.Id))
                .ToListAsync(cancellationToken);
        if (doctors.Count != doctorIds.Length)
        {
            return ValidationFailure("doctorIds", "One or more doctors were not found.");
        }

        service.Name = name;
        service.Description = NormalizeOptional(request.Description);
        service.DurationMinutes = request.DurationMinutes;
        service.Price = request.Price;
        service.IsActive = request.IsActive;

        var desiredResourceTypeIds = resourceTypeIds.ToHashSet();
        foreach (var existing in service.RequiredResourceTypes
                     .Where(requirement => !desiredResourceTypeIds.Contains(requirement.ResourceTypeId))
                     .ToArray())
        {
            service.RequiredResourceTypes.Remove(existing);
        }

        foreach (var resourceType in resourceTypes.Where(resourceType =>
                     service.RequiredResourceTypes.All(requirement =>
                         requirement.ResourceTypeId != resourceType.Id)))
        {
            service.RequiredResourceTypes.Add(new ServiceResourceType
            {
                ServiceId = service.Id,
                ResourceTypeId = resourceType.Id,
                ResourceType = resourceType,
            });
        }

        var desiredDoctorIds = doctorIds.ToHashSet();
        foreach (var existing in service.Doctors
                     .Where(doctorService => !desiredDoctorIds.Contains(doctorService.DoctorId))
                     .ToArray())
        {
            service.Doctors.Remove(existing);
        }

        foreach (var doctor in doctors.Where(doctor =>
                     service.Doctors.All(doctorService => doctorService.DoctorId != doctor.Id)))
        {
            service.Doctors.Add(new DoctorService
            {
                ServiceId = service.Id,
                DoctorId = doctor.Id,
                Doctor = doctor,
            });
        }

        await _db.SaveChangesAsync(cancellationToken);

        return Result<ServiceResponse>.Success(ServiceResponseFactory.ToResponse(service));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Result<ServiceResponse> ValidationFailure(string field, string message) =>
        Result<ServiceResponse>.Failure(
            Error.Validation(
                ValidationErrorCodes.ValidationFailed,
                "One or more validation errors occurred.",
                new Dictionary<string, string[]> { [field] = [message] }));
}
