using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Customers.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Customers.GetMyCustomerProfile;

public sealed class GetMyCustomerProfileHandler
    : IRequestHandler<GetMyCustomerProfileRequest, Result<CustomerProfileResponse>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;

    public GetMyCustomerProfileHandler(AppDbContext db, ICurrentUser currentUser, AuditTrail auditTrail)
    {
        _db = db;
        _currentUser = currentUser;
        _auditTrail = auditTrail;
    }

    public async Task<Result<CustomerProfileResponse>> HandleAsync(
        GetMyCustomerProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated || _currentUser.UserId is null)
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.Unauthorized(OwnershipChecks.UnauthorizedCode, "Authentication is required."));
        }

        var customer = await _db.Customers
            .AsNoTracking()
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(
                candidate => candidate.UserId == _currentUser.UserId.Value,
                cancellationToken);

        if (customer is null)
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.NotFound("customer_profile_not_found", "No customer profile exists for the signed-in user."));
        }

        _auditTrail.Record(
            "customer_profile_viewed",
            nameof(Customer),
            customer.Id.ToString(),
            newValues: new
            {
                accessedBy = _currentUser.UserId,
                scope = "self",
            });
        await _db.SaveChangesAsync(cancellationToken);

        return Result<CustomerProfileResponse>.Success(
            CustomerResponseFactory.ToProfile(customer, includeAdminFields: false));
    }
}
