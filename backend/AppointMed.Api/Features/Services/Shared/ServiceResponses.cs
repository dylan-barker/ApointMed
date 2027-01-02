using AppointMed.Api.Domain.Entities;

namespace AppointMed.Api.Features.Services.Shared;

public sealed record ResourceTypeRefResponse(Guid Id, string Name);

public sealed record DoctorRefResponse(Guid Id, string FirstName, string LastName);

public sealed record ServiceResponse(
    Guid Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price,
    bool IsActive,
    IReadOnlyList<ResourceTypeRefResponse> RequiredResourceTypes,
    IReadOnlyList<DoctorRefResponse> Doctors,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record ServiceSummaryResponse(
    Guid Id,
    string Name,
    int DurationMinutes,
    decimal Price,
    bool IsActive,
    IReadOnlyList<ResourceTypeRefResponse> RequiredResourceTypes,
    IReadOnlyList<DoctorRefResponse> Doctors);

public static class ServiceResponseFactory
{
    public static ServiceResponse ToResponse(Service service) =>
        new(
            service.Id,
            service.Name,
            service.Description,
            service.DurationMinutes,
            service.Price,
            service.IsActive,
            MapRequiredResourceTypes(service),
            MapDoctors(service),
            service.CreatedAtUtc,
            service.UpdatedAtUtc);

    public static ServiceSummaryResponse ToSummary(Service service) =>
        new(
            service.Id,
            service.Name,
            service.DurationMinutes,
            service.Price,
            service.IsActive,
            MapRequiredResourceTypes(service),
            MapDoctors(service));

    private static ResourceTypeRefResponse[] MapRequiredResourceTypes(Service service) =>
        service.RequiredResourceTypes
            .OrderBy(requirement => requirement.ResourceType?.Name, StringComparer.Ordinal)
            .Select(requirement => new ResourceTypeRefResponse(
                requirement.ResourceTypeId,
                requirement.ResourceType?.Name ?? string.Empty))
            .ToArray();

    private static DoctorRefResponse[] MapDoctors(Service service) =>
        service.Doctors
            .OrderBy(doctorService => doctorService.Doctor?.User?.LastName, StringComparer.Ordinal)
            .ThenBy(doctorService => doctorService.Doctor?.User?.FirstName, StringComparer.Ordinal)
            .Select(doctorService => new DoctorRefResponse(
                doctorService.DoctorId,
                doctorService.Doctor?.User?.FirstName ?? string.Empty,
                doctorService.Doctor?.User?.LastName ?? string.Empty))
            .ToArray();
}
