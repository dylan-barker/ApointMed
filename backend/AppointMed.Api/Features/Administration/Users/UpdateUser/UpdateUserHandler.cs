using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Authentication;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Administration.Users.UpdateUser;

public sealed class UpdateUserHandler : IRequestHandler<UpdateUserRequest, Result<UserResponse>>
{
    private const long AdministratorLockKey = 736271001;

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuthSessionService _authSessions;
    private readonly AuditTrail _auditTrail;

    public UpdateUserHandler(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuthSessionService authSessions,
        AuditTrail auditTrail)
    {
        _db = db;
        _userManager = userManager;
        _authSessions = authSessions;
        _auditTrail = auditTrail;
    }

    public async Task<Result<UserResponse>> HandleAsync(
        UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == request.Id,
            cancellationToken);
        if (user is null)
        {
            return Result<UserResponse>.Failure(
                Error.NotFound("user_not_found", "User account was not found."));
        }

        var email = request.Email.Trim();
        var existingByEmail = await _userManager.FindByEmailAsync(email);
        if (existingByEmail is not null && existingByEmail.Id != user.Id)
        {
            return Result<UserResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var existingByUserName = await _userManager.FindByNameAsync(email);
        if (existingByUserName is not null && existingByUserName.Id != user.Id)
        {
            return Result<UserResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var roles = (await _userManager.GetRolesAsync(user))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        var isAdministrator = roles.Contains(Role.Administrator.ToString(), StringComparer.Ordinal);
        var deactivating = user.IsActive && !request.IsActive;
        var activeStateChanging = user.IsActive != request.IsActive;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        if (isAdministrator && deactivating)
        {
            await _db.Database.ExecuteSqlRawAsync(
                $"SELECT pg_advisory_xact_lock({AdministratorLockKey})",
                cancellationToken);

            var adminRoleId = await _db.Roles
                .Where(role => role.Name == Role.Administrator.ToString())
                .Select(role => role.Id)
                .SingleAsync(cancellationToken);
            var activeAdministrators = await _db.Users.CountAsync(
                candidate =>
                    candidate.IsActive &&
                    _db.UserRoles.Any(userRole =>
                        userRole.UserId == candidate.Id && userRole.RoleId == adminRoleId),
                cancellationToken);
            if (activeAdministrators <= 1)
            {
                return Result<UserResponse>.Failure(
                    Error.Conflict(
                        "last_administrator_required",
                        "At least one active administrator must remain."));
            }
        }

        var oldValues = new
        {
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            phoneNumber = user.PhoneNumber,
            isActive = user.IsActive,
        };

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            user.Email = email;
            user.UserName = email;
            user.NormalizedEmail = _userManager.NormalizeEmail(email);
            user.NormalizedUserName = _userManager.NormalizeName(email);
            user.EmailConfirmed = false;
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = NormalizeOptional(request.PhoneNumber);
        user.IsActive = request.IsActive;

        if (activeStateChanging)
        {
            var doctor = await _db.Doctors.SingleOrDefaultAsync(
                candidate => candidate.UserId == user.Id,
                cancellationToken);
            if (doctor is not null)
            {
                doctor.IsActive = request.IsActive;
            }

            var customer = await _db.Customers.SingleOrDefaultAsync(
                candidate => candidate.UserId == user.Id,
                cancellationToken);
            if (customer is not null)
            {
                customer.IsActive = request.IsActive;
            }
        }

        if (deactivating)
        {
            await _authSessions.RevokeAllSessionsAsync(user.Id, cancellationToken);
        }

        _auditTrail.Record(
            deactivating ? "user_deactivated" : "user_updated",
            nameof(ApplicationUser),
            user.Id.ToString(),
            oldValues,
            new
            {
                email = user.Email,
                firstName = user.FirstName,
                lastName = user.LastName,
                phoneNumber = user.PhoneNumber,
                isActive = user.IsActive,
                roles,
            });

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<UserResponse>.Success(
            AdministrationResponseFactory.ToResponse(user, roles));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
