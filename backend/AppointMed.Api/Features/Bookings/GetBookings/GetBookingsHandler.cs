using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Bookings.Shared;
using AppointMed.Api.Infrastructure.Bookings;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Bookings.GetBookings;

public sealed class GetBookingsHandler
    : IRequestHandler<GetBookingsRequest, Result<PagedResult<BookingResponse>>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _timeProvider;

    public GetBookingsHandler(
        AppDbContext db,
        ICurrentUser currentUser,
        TimeProvider timeProvider)
    {
        _db = db;
        _currentUser = currentUser;
        _timeProvider = timeProvider;
    }

    public async Task<Result<PagedResult<BookingResponse>>> HandleAsync(
        GetBookingsRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<PagedResult<BookingResponse>>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."));
        }

        Guid? forcedDoctorId = null;
        Guid? forcedCustomerId = null;
        if (!_currentUser.HasPermission(Permissions.BookingsRead))
        {
            if (_currentUser.HasPermission(Permissions.BookingsReadAssigned))
            {
                var doctorId = await _db.Doctors
                    .AsNoTracking()
                    .Where(doctor => doctor.UserId == _currentUser.UserId.Value)
                    .Select(doctor => (Guid?)doctor.Id)
                    .SingleOrDefaultAsync(cancellationToken);
                if (doctorId is null)
                {
                    return Result<PagedResult<BookingResponse>>.Failure(Error.Forbidden(
                        OwnershipChecks.ForbiddenCode,
                        "No doctor profile exists for the signed-in user."));
                }

                if (request.DoctorId is not null && request.DoctorId != doctorId)
                {
                    return Result<PagedResult<BookingResponse>>.Failure(Error.Forbidden(
                        OwnershipChecks.ForbiddenCode,
                        "You may only view bookings assigned to your doctor profile."));
                }

                forcedDoctorId = doctorId;
            }
            else if (_currentUser.HasPermission(Permissions.BookingsReadOwn))
            {
                var customerId = await _db.Customers
                    .AsNoTracking()
                    .Where(customer => customer.UserId == _currentUser.UserId.Value)
                    .Select(customer => (Guid?)customer.Id)
                    .SingleOrDefaultAsync(cancellationToken);
                if (customerId is null)
                {
                    return Result<PagedResult<BookingResponse>>.Failure(Error.Forbidden(
                        OwnershipChecks.ForbiddenCode,
                        "No customer profile exists for the signed-in user."));
                }

                if (request.CustomerId is not null && request.CustomerId != customerId)
                {
                    return Result<PagedResult<BookingResponse>>.Failure(Error.Forbidden(
                        OwnershipChecks.ForbiddenCode,
                        "You may only view your own bookings."));
                }

                forcedCustomerId = customerId;
            }
            else
            {
                return Result<PagedResult<BookingResponse>>.Failure(Error.Forbidden(
                    OwnershipChecks.ForbiddenCode,
                    "You do not have permission to view bookings."));
            }
        }

        var query = _db.Bookings.AsNoTracking().AsQueryable();
        var doctorFilter = forcedDoctorId ?? request.DoctorId;
        if (doctorFilter is not null)
        {
            query = query.Where(booking => booking.DoctorId == doctorFilter.Value);
        }

        var customerFilter = forcedCustomerId ?? request.CustomerId;
        if (customerFilter is not null)
        {
            query = query.Where(booking => booking.CustomerId == customerFilter.Value);
        }

        BookingStatus? statusFilter = null;
        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!Enum.TryParse<BookingStatus>(request.Status, ignoreCase: true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                return Result<PagedResult<BookingResponse>>.Failure(Error.Validation(
                    ValidationErrorCodes.ValidationFailed,
                    "One or more validation errors occurred.",
                    new Dictionary<string, string[]>
                    {
                        ["status"] = ["The status filter is not valid."],
                    }));
            }

            statusFilter = parsedStatus;
        }

        if (statusFilter is not null)
        {
            query = query.Where(booking => booking.Status == statusFilter.Value);
        }

        if (request.From is not null)
        {
            var fromUtc = request.From.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(booking => booking.StartDateTimeUtc >= fromUtc);
        }

        if (request.To is not null)
        {
            var toUtc = request.To.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(booking => booking.StartDateTimeUtc < toUtc);
        }

        var scope = request.Scope ?? BookingListScope.All;
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        if (scope == BookingListScope.Upcoming)
        {
            query = query.Where(booking =>
                booking.StartDateTimeUtc >= nowUtc &&
                (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed));
        }
        else if (scope == BookingListScope.Past)
        {
            query = query.Where(booking => booking.StartDateTimeUtc < nowUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var ordered = scope == BookingListScope.Upcoming
            ? query.OrderBy(booking => booking.StartDateTimeUtc).ThenBy(booking => booking.Id)
            : query.OrderByDescending(booking => booking.StartDateTimeUtc).ThenBy(booking => booking.Id);
        var bookings = await ordered
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);
        var bookingIds = bookings.Select(booking => booking.Id).ToArray();
        var resources = bookingIds.Length == 0
            ? []
            : await _db.BookingResources
                .AsNoTracking()
                .Where(resource => bookingIds.Contains(resource.BookingId))
                .ToListAsync(cancellationToken);
        var resourcesByBooking = resources.ToLookup(resource => resource.BookingId);
        var items = bookings
            .Select(booking => BookingResponseFactory.FromSnapshot(
                BookingSnapshotFactory.Create(booking, resourcesByBooking[booking.Id])))
            .ToArray();

        return Result<PagedResult<BookingResponse>>.Success(
            new PagedResult<BookingResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
