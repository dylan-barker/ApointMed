using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace AppointMed.Api.Features.Administration.Users.CreateUser;

public sealed class CreateUserHandler : IRequestHandler<CreateUserRequest, Result<UserResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly AuditTrail _auditTrail;

    public CreateUserHandler(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        AuditTrail auditTrail)
    {
        _userManager = userManager;
        _db = db;
        _auditTrail = auditTrail;
    }

    public async Task<Result<UserResponse>> HandleAsync(
        CreateUserRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return Result<UserResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = NormalizeOptional(request.PhoneNumber),
            IsActive = true,
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return MapFailure(createResult);
        }

        // Doctor and patient accounts are created through their own flows so profiles stay consistent.
        var roleResult = await _userManager.AddToRoleAsync(user, Role.Administrator.ToString());
        if (!roleResult.Succeeded)
        {
            return MapFailure(roleResult);
        }

        await _db.Entry(user).ReloadAsync(cancellationToken);
        _auditTrail.Record(
            "user_created",
            nameof(ApplicationUser),
            user.Id.ToString(),
            newValues: new
            {
                email,
                firstName = user.FirstName,
                lastName = user.LastName,
                phoneNumber = user.PhoneNumber,
                isActive = user.IsActive,
                roles = new[] { Role.Administrator.ToString() },
            });
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<UserResponse>.Success(
            AdministrationResponseFactory.ToResponse(user, [Role.Administrator.ToString()]));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Result<UserResponse> MapFailure(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return Result<UserResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var errors = result.Errors
            .GroupBy(error => FieldFor(error.Code))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).Distinct().ToArray());

        return Result<UserResponse>.Failure(
            Error.Validation(
                ValidationErrorCodes.ValidationFailed,
                "One or more validation errors occurred.",
                errors));
    }

    private static string FieldFor(string code)
    {
        if (code.StartsWith("Password", StringComparison.Ordinal))
        {
            return "password";
        }

        if (code.Contains("Email", StringComparison.Ordinal) || code.Contains("UserName", StringComparison.Ordinal))
        {
            return "email";
        }

        return "request";
    }
}
