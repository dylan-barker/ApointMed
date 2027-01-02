using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Customers.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerHandler : IRequestHandler<UpdateCustomerRequest, Result<CustomerProfileResponse>>
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;

    public UpdateCustomerHandler(
        AppDbContext db,
        UserManager<ApplicationUser> userManager,
        ICurrentUser currentUser,
        AuditTrail auditTrail)
    {
        _db = db;
        _userManager = userManager;
        _currentUser = currentUser;
        _auditTrail = auditTrail;
    }

    public async Task<Result<CustomerProfileResponse>> HandleAsync(
        UpdateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);

        if (customer is null)
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.NotFound("customer_not_found", "Customer profile was not found."));
        }

        var ownership = OwnershipChecks.EnsureOwner(_currentUser, customer.UserId, Permissions.CustomersManage);
        if (!ownership.IsSuccess)
        {
            return Result<CustomerProfileResponse>.Failure(ownership.Error);
        }

        var isAdministrator = _currentUser.HasPermission(Permissions.CustomersManage);
        if (!isAdministrator && !_currentUser.HasPermission(Permissions.ProfileManageOwn))
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.Forbidden(OwnershipChecks.ForbiddenCode, "You do not have permission to update your profile."));
        }

        var user = customer.User;
        var email = request.Email.Trim();
        var phoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
        var existingByEmail = await _userManager.FindByEmailAsync(email);
        if (existingByEmail is not null && existingByEmail.Id != user.Id)
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var existingByUserName = await _userManager.FindByNameAsync(email);
        if (existingByUserName is not null && existingByUserName.Id != user.Id)
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.Conflict("email_already_registered", "An account with this email already exists."));
        }

        var oldValues = new
        {
            email = user.Email,
            firstName = user.FirstName,
            lastName = user.LastName,
            phoneNumber = user.PhoneNumber,
        };

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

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
        user.PhoneNumber = phoneNumber;

        _auditTrail.Record(
            "customer_profile_updated",
            nameof(Customer),
            customer.Id.ToString(),
            oldValues,
            newValues: new
            {
                email = user.Email,
                firstName = user.FirstName,
                lastName = user.LastName,
                phoneNumber = user.PhoneNumber,
            });

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Result<CustomerProfileResponse>.Success(
            CustomerResponseFactory.ToProfile(customer, includeAdminFields: isAdministrator));
    }
}
