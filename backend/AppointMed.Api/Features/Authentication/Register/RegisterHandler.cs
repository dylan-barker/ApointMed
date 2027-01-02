using System.Text.Json;
using AppointMed.Api.Common.Configuration;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Authentication;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace AppointMed.Api.Features.Authentication.Register;

public sealed class RegisterHandler : IRequestHandler<RegisterRequest, Result<AuthResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly IAuthSessionService _authSessionService;
    private readonly PrivacyOptions _privacyOptions;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RegisterHandler> _logger;

    public RegisterHandler(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        IAuthSessionService authSessionService,
        IOptions<PrivacyOptions> privacyOptions,
        TimeProvider timeProvider,
        ILogger<RegisterHandler> logger)
    {
        _userManager = userManager;
        _db = db;
        _authSessionService = authSessionService;
        _privacyOptions = privacyOptions.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<AuthResponse>> HandleAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var consentAtUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var consentVersion = _privacyOptions.NoticeVersion;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            IsActive = true,
            PrivacyConsentAtUtc = consentAtUtc,
            PrivacyConsentVersion = consentVersion,
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            return MapFailure(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, Role.Patient.ToString());
        if (!roleResult.Succeeded)
        {
            return MapFailure(roleResult);
        }

        var customer = new Customer
        {
            UserId = user.Id,
            IsActive = true,
        };
        _db.Customers.Add(customer);

        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "privacy_consent_recorded",
            EntityName = nameof(ApplicationUser),
            EntityId = user.Id.ToString(),
            NewValues = JsonSerializer.Serialize(new
            {
                consentVersion,
                consentAtUtc,
            }),
        });
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = user.Id,
            Action = "customer_profile_created",
            EntityName = nameof(Customer),
            EntityId = customer.Id.ToString(),
            NewValues = JsonSerializer.Serialize(new
            {
                email,
                firstName = user.FirstName,
                lastName = user.LastName,
                phoneNumber = user.PhoneNumber,
                isActive = customer.IsActive,
            }),
        });

        await _db.SaveChangesAsync(cancellationToken);

        var response = await _authSessionService.IssueAsync(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Patient account registered. UserId: {UserId}, PrivacyNoticeVersion: {PrivacyNoticeVersion}",
            user.Id,
            consentVersion);

        return Result<AuthResponse>.Success(response);
    }

    private static Result<AuthResponse> MapFailure(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return Result<AuthResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var errors = result.Errors
            .GroupBy(error => FieldFor(error.Code))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).Distinct().ToArray());

        return Result<AuthResponse>.Failure(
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
