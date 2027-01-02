using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Bookings;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Bookings.Shared;

public sealed record BookingResourceResponse(
    Guid ResourceId,
    int CapacityUnit,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc);

public sealed record BookingResponse(
    Guid Id,
    Guid CustomerId,
    Guid DoctorId,
    Guid ServiceId,
    DateTime StartDateTimeUtc,
    DateTime EndDateTimeUtc,
    BookingStatus Status,
    string? Notes,
    decimal PriceAtBooking,
    int DoctorCapacityUnit,
    DateTime? PendingExpiresAtUtc,
    CancellationReason? CancellationReason,
    DateTime? CancelledAtUtc,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<BookingResourceResponse> Resources);

public static class BookingResponseFactory
{
    public static BookingResponse FromSnapshot(BookingSnapshot snapshot) =>
        new(
            snapshot.Id,
            snapshot.CustomerId,
            snapshot.DoctorId,
            snapshot.ServiceId,
            snapshot.StartDateTimeUtc,
            snapshot.EndDateTimeUtc,
            snapshot.Status,
            snapshot.Notes,
            snapshot.PriceAtBooking,
            snapshot.DoctorCapacityUnit,
            snapshot.PendingExpiresAtUtc,
            snapshot.CancellationReason,
            snapshot.CancelledAtUtc,
            snapshot.CreatedAtUtc,
            snapshot.UpdatedAtUtc,
            snapshot.Resources
                .Select(resource => new BookingResourceResponse(
                    resource.ResourceId,
                    resource.CapacityUnit,
                    resource.StartDateTimeUtc,
                    resource.EndDateTimeUtc))
                .ToArray());
}

public static class BookingAccess
{
    public static Result EnsureRead(ICurrentUser currentUser, Booking booking)
    {
        var authentication = EnsureAuthenticated(currentUser);
        if (authentication.IsFailure)
        {
            return authentication;
        }

        if (currentUser.HasPermission(Permissions.BookingsRead) ||
            (currentUser.HasPermission(Permissions.BookingsReadOwn) &&
             booking.Customer.UserId == currentUser.UserId) ||
            (currentUser.HasPermission(Permissions.BookingsReadAssigned) &&
             booking.Doctor.UserId == currentUser.UserId))
        {
            return Result.Success();
        }

        return Result.Failure(OwnershipChecks.EnsurePermission(currentUser, Permissions.BookingsRead).Error);
    }

    public static Result EnsureReschedule(ICurrentUser currentUser, Booking booking)
    {
        var authentication = EnsureAuthenticated(currentUser);
        if (authentication.IsFailure)
        {
            return authentication;
        }

        if (currentUser.HasPermission(Permissions.BookingsManage) ||
            (currentUser.HasPermission(Permissions.BookingsRescheduleOwn) &&
             booking.Customer.UserId == currentUser.UserId))
        {
            return Result.Success();
        }

        return Result.Failure(Error.Forbidden(
            OwnershipChecks.ForbiddenCode,
            "You may only reschedule your own bookings."));
    }

    public static Result EnsureManaged(ICurrentUser currentUser, Booking booking)
    {
        var authentication = EnsureAuthenticated(currentUser);
        if (authentication.IsFailure)
        {
            return authentication;
        }

        if (currentUser.HasPermission(Permissions.BookingsManage) ||
            (currentUser.HasPermission(Permissions.BookingsManageAssigned) &&
             booking.Doctor.UserId == currentUser.UserId))
        {
            return Result.Success();
        }

        return Result.Failure(Error.Forbidden(
            OwnershipChecks.ForbiddenCode,
            "You do not have permission to manage this booking."));
    }

    public static Result EnsureCancellation(
        ICurrentUser currentUser,
        Booking booking,
        out bool isStaff)
    {
        isStaff = false;
        var authentication = EnsureAuthenticated(currentUser);
        if (authentication.IsFailure)
        {
            return authentication;
        }

        if (currentUser.HasPermission(Permissions.BookingsManage))
        {
            isStaff = true;
            return Result.Success();
        }

        if (currentUser.HasPermission(Permissions.BookingsCancelOwn) &&
            booking.Customer.UserId == currentUser.UserId)
        {
            return Result.Success();
        }

        return Result.Failure(Error.Forbidden(
            OwnershipChecks.ForbiddenCode,
            "You do not have permission to cancel this booking."));
    }

    private static Result EnsureAuthenticated(ICurrentUser currentUser) =>
        currentUser.IsAuthenticated && currentUser.UserId is not null
            ? Result.Success()
            : Result.Failure(Error.Unauthorized(
                OwnershipChecks.UnauthorizedCode,
                "Authentication is required."));
}
