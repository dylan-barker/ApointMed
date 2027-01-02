using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Customers.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;

namespace AppointMed.Api.Features.Customers.CreateCustomer;

public sealed class CreateCustomerHandler : IRequestHandler<CreateCustomerRequest, Result<CustomerProfileResponse>>
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _db;
    private readonly AuditTrail _auditTrail;
    private readonly ILogger<CreateCustomerHandler> _logger;

    public CreateCustomerHandler(
        UserManager<ApplicationUser> userManager,
        AppDbContext db,
        AuditTrail auditTrail,
        ILogger<CreateCustomerHandler> logger)
    {
        _userManager = userManager;
        _db = db;
        _auditTrail = auditTrail;
        _logger = logger;
    }

    public async Task<Result<CustomerProfileResponse>> HandleAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = phoneNumber,
            IsActive = true,
        };

        var createResult = await _userManager.CreateAsync(user);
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
            User = user,
            IsActive = true,
        };

        _db.Customers.Add(customer);
        _auditTrail.Record(
            "customer_profile_created",
            nameof(Customer),
            customer.Id.ToString(),
            newValues: new
            {
                email,
                firstName = user.FirstName,
                lastName = user.LastName,
                phoneNumber = user.PhoneNumber,
                isActive = customer.IsActive,
            });

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation("Customer profile created by staff. CustomerId: {CustomerId}", customer.Id);

        return Result<CustomerProfileResponse>.Success(CustomerResponseFactory.ToProfile(customer, includeAdminFields: true));
    }

    private static Result<CustomerProfileResponse> MapFailure(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var errors = result.Errors
            .GroupBy(error => FieldFor(error.Code))
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Description).Distinct().ToArray());

        return Result<CustomerProfileResponse>.Failure(
            Error.Validation(
                ValidationErrorCodes.ValidationFailed,
                "One or more validation errors occurred.",
                errors));
    }

    private static string FieldFor(string code)
    {
        if (code.Contains("Email", StringComparison.Ordinal) || code.Contains("UserName", StringComparison.Ordinal))
        {
            return "email";
        }

        return "request";
    }
}
