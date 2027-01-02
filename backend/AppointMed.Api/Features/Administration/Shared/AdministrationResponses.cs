using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.Shared;

public sealed record UserResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    bool IsActive,
    IReadOnlyList<string> Roles,
    DateTime? LastLoginAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PermissionResponse(string Name, string Description);

public sealed record RoleResponse(Guid Id, string Name, IReadOnlyList<PermissionResponse> Permissions);

public sealed record BookingPolicyResponse(
    string ClinicTimeZoneId,
    int PendingHoldHours,
    int PendingExpiryBeforeAppointmentMinutes,
    int PatientCancellationCutoffHours,
    int MinimumBookingNoticeMinutes,
    int BookingWindowDays,
    int SlotIntervalMinutes,
    DateTime UpdatedAtUtc);

public static class AdministrationResponseFactory
{
    public static UserResponse ToResponse(ApplicationUser user, IReadOnlyList<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            user.PhoneNumber,
            user.IsActive,
            roles,
            user.LastLoginAtUtc,
            user.CreatedAtUtc,
            user.UpdatedAtUtc);

    public static PermissionResponse ToResponse(Permission permission) =>
        new(permission.Name, permission.Description);

    public static RoleResponse ToResponse(ApplicationRole role, IEnumerable<Permission> permissions) =>
        new(
            role.Id,
            role.Name ?? string.Empty,
            permissions
                .OrderBy(permission => permission.Name, StringComparer.Ordinal)
                .Select(ToResponse)
                .ToArray());

    public static BookingPolicyResponse ToResponse(BookingPolicy policy) =>
        new(
            policy.ClinicTimeZoneId,
            policy.PendingHoldHours,
            policy.PendingExpiryBeforeAppointmentMinutes,
            policy.PatientCancellationCutoffHours,
            policy.MinimumBookingNoticeMinutes,
            policy.BookingWindowDays,
            policy.SlotIntervalMinutes,
            policy.UpdatedAtUtc);
}
