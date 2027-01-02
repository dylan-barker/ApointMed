using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Privacy.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Privacy.ExportPersonalData;

public sealed class ExportPersonalDataHandler
    : IRequestHandler<ExportPersonalDataRequest, Result<PersonalDataExportResponse>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;

    public ExportPersonalDataHandler(
        AppDbContext db,
        ICurrentUser currentUser,
        AuditTrail auditTrail)
    {
        _db = db;
        _currentUser = currentUser;
        _auditTrail = auditTrail;
    }

    public async Task<Result<PersonalDataExportResponse>> HandleAsync(
        ExportPersonalDataRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<PersonalDataExportResponse>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."));
        }

        var userId = _currentUser.UserId.Value;
        var user = await _db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null)
        {
            return Result<PersonalDataExportResponse>.Failure(
                Error.NotFound("user_not_found", "User account was not found."));
        }

        var roles = await _db.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == userId)
            .Join(
                _db.Roles.AsNoTracking(),
                userRole => userRole.RoleId,
                role => role.Id,
                (_, role) => role.Name!)
            .OrderBy(name => name)
            .ToArrayAsync(cancellationToken);

        var customer = await _db.Customers
            .AsNoTracking()
            .Where(candidate => candidate.UserId == userId)
            .Select(candidate => new PersonalDataCustomerResponse(
                candidate.Id,
                candidate.IsActive,
                candidate.CreatedAtUtc,
                candidate.UpdatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);

        var bookings = await _db.Bookings
            .AsNoTracking()
            .Where(booking => booking.Customer.UserId == userId)
            .OrderByDescending(booking => booking.StartDateTimeUtc)
            .Select(booking => new PersonalDataBookingResponse(
                booking.Id,
                booking.Doctor.User.FirstName,
                booking.Doctor.User.LastName,
                booking.Service.Name,
                booking.StartDateTimeUtc,
                booking.EndDateTimeUtc,
                booking.Status,
                booking.Notes,
                booking.PriceAtBooking,
                booking.CancellationReason,
                booking.CancelledAtUtc,
                booking.CreatedAtUtc,
                booking.UpdatedAtUtc))
            .ToArrayAsync(cancellationToken);

        var privacyRequests = await _db.PrivacyRequests
            .AsNoTracking()
            .Where(privacyRequest => privacyRequest.UserId == userId)
            .OrderByDescending(privacyRequest => privacyRequest.CreatedAtUtc)
            .Select(privacyRequest => new PrivacyRequestResponse(
                privacyRequest.Id,
                privacyRequest.Type,
                privacyRequest.Status,
                privacyRequest.Resolution,
                privacyRequest.ResolvedAtUtc,
                privacyRequest.CreatedAtUtc,
                privacyRequest.UpdatedAtUtc))
            .ToArrayAsync(cancellationToken);

        _auditTrail.Record(
            "personal_data_exported",
            nameof(ApplicationUser),
            userId.ToString(),
            newValues: new { scope = "self" });
        await _db.SaveChangesAsync(cancellationToken);

        return Result<PersonalDataExportResponse>.Success(
            new PersonalDataExportResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.FirstName,
                user.LastName,
                user.PhoneNumber,
                roles,
                user.PrivacyConsentAtUtc,
                user.PrivacyConsentVersion,
                user.CreatedAtUtc,
                user.UpdatedAtUtc,
                user.LastLoginAtUtc,
                customer,
                bookings,
                privacyRequests));
    }
}
