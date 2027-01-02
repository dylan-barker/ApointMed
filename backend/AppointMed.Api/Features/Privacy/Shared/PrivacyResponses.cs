using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Privacy.Shared;

public sealed record PrivacyRequestResponse(
    Guid Id,
    PrivacyRequestType Type,
    PrivacyRequestStatus Status,
    string? Resolution,
    DateTime? ResolvedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record AdminPrivacyRequestResponse(
    Guid Id,
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    PrivacyRequestType Type,
    PrivacyRequestStatus Status,
    string? Resolution,
    DateTime? ResolvedAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PersonalDataCustomerResponse(
    Guid Id,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PersonalDataBookingResponse(
    Guid Id,
    string DoctorFirstName,
    string DoctorLastName,
    string ServiceName,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    BookingStatus Status,
    string? Notes,
    decimal PriceAtBooking,
    CancellationReason? CancellationReason,
    DateTime? CancelledAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record PersonalDataExportResponse(
    Guid UserId,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    IReadOnlyList<string> Roles,
    DateTime? PrivacyConsentAtUtc,
    string? PrivacyConsentVersion,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    DateTime? LastLoginAtUtc,
    PersonalDataCustomerResponse? Customer,
    IReadOnlyList<PersonalDataBookingResponse> Bookings,
    IReadOnlyList<PrivacyRequestResponse> PrivacyRequests);

public static class PrivacyResponseFactory
{
    public static PrivacyRequestResponse ToResponse(PrivacyRequest request) =>
        new(
            request.Id,
            request.Type,
            request.Status,
            request.Resolution,
            request.ResolvedAtUtc,
            request.CreatedAtUtc,
            request.UpdatedAtUtc);

    public static AdminPrivacyRequestResponse ToAdminResponse(PrivacyRequest request, ApplicationUser user) =>
        new(
            request.Id,
            request.UserId,
            user.Email ?? string.Empty,
            user.FirstName,
            user.LastName,
            request.Type,
            request.Status,
            request.Resolution,
            request.ResolvedAtUtc,
            request.CreatedAtUtc,
            request.UpdatedAtUtc);
}
