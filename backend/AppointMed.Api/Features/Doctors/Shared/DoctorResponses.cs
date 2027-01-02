using AppointMed.Api.Domain.Entities;

namespace AppointMed.Api.Features.Doctors.Shared;

public sealed record SpecialtyRefResponse(Guid Id, string Name);

public sealed record DoctorServiceRefResponse(
    Guid Id,
    string Name,
    int DurationMinutes,
    decimal Price,
    bool IsActive);

public sealed record DoctorProfileResponse(
    Guid Id,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? PracticeNumber,
    string? Bio,
    int Capacity,
    bool IsActive,
    IReadOnlyList<SpecialtyRefResponse> Specialties,
    IReadOnlyList<DoctorServiceRefResponse> Services,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record DoctorSummaryResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? PracticeNumber,
    string? Bio,
    int Capacity,
    bool IsActive,
    IReadOnlyList<SpecialtyRefResponse> Specialties,
    IReadOnlyList<DoctorServiceRefResponse> Services);

public sealed record SpecialtyResponse(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public static class DoctorResponseFactory
{
    public static DoctorProfileResponse ToProfile(Doctor doctor) =>
        new(
            doctor.Id,
            doctor.UserId,
            doctor.User.Email ?? string.Empty,
            doctor.User.FirstName,
            doctor.User.LastName,
            doctor.User.PhoneNumber,
            doctor.PracticeNumber,
            doctor.Bio,
            doctor.Capacity,
            doctor.IsActive,
            MapSpecialties(doctor),
            MapServices(doctor),
            doctor.CreatedAtUtc,
            doctor.UpdatedAtUtc);

    public static DoctorSummaryResponse ToSummary(Doctor doctor) =>
        new(
            doctor.Id,
            doctor.User.Email ?? string.Empty,
            doctor.User.FirstName,
            doctor.User.LastName,
            doctor.User.PhoneNumber,
            doctor.PracticeNumber,
            doctor.Bio,
            doctor.Capacity,
            doctor.IsActive,
            MapSpecialties(doctor),
            MapServices(doctor));

    public static SpecialtyResponse ToSpecialty(Specialty specialty) =>
        new(
            specialty.Id,
            specialty.Name,
            specialty.Description,
            specialty.IsActive,
            specialty.CreatedAtUtc,
            specialty.UpdatedAtUtc);

    private static SpecialtyRefResponse[] MapSpecialties(Doctor doctor) =>
        doctor.Specialties
            .OrderBy(doctorSpecialty => doctorSpecialty.Specialty?.Name, StringComparer.Ordinal)
            .Select(doctorSpecialty => new SpecialtyRefResponse(
                doctorSpecialty.SpecialtyId,
                doctorSpecialty.Specialty?.Name ?? string.Empty))
            .ToArray();

    private static DoctorServiceRefResponse[] MapServices(Doctor doctor) =>
        doctor.Services
            .OrderBy(doctorService => doctorService.Service?.Name, StringComparer.Ordinal)
            .Select(doctorService => new DoctorServiceRefResponse(
                doctorService.ServiceId,
                doctorService.Service?.Name ?? string.Empty,
                doctorService.Service?.DurationMinutes ?? 0,
                doctorService.Service?.Price ?? 0m,
                doctorService.Service?.IsActive ?? false))
            .ToArray();
}
