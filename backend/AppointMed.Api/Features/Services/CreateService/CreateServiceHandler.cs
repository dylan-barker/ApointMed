using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Services.CreateService;

public sealed class CreateServiceHandler : IRequestHandler<CreateServiceRequest, Result<ServiceResponse>>
{
    private readonly AppDbContext _db;

    public CreateServiceHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<ServiceResponse>> HandleAsync(
        CreateServiceRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var normalized = name.ToLowerInvariant();
        if (await _db.Services.AnyAsync(
                service => service.Name.ToLower() == normalized,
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

        var service = new Service
        {
            Name = name,
            Description = NormalizeOptional(request.Description),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price,
            IsActive = true,
        };

        foreach (var resourceType in resourceTypes)
        {
            service.RequiredResourceTypes.Add(new ServiceResourceType
            {
                ServiceId = service.Id,
                ResourceTypeId = resourceType.Id,
                ResourceType = resourceType,
            });
        }

        foreach (var doctor in doctors)
        {
            service.Doctors.Add(new DoctorService
            {
                ServiceId = service.Id,
                DoctorId = doctor.Id,
                Doctor = doctor,
            });
        }

        _db.Services.Add(service);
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
