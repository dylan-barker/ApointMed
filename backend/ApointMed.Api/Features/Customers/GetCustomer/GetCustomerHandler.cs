using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Domain.Entities;
using ApointMed.Api.Features.Customers.Shared;
using ApointMed.Api.Infrastructure.Auditing;
using ApointMed.Api.Infrastructure.Identity;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Customers.GetCustomer;

public sealed class GetCustomerHandler : IRequestHandler<GetCustomerRequest, Result<CustomerProfileResponse>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;

    public GetCustomerHandler(AppDbContext db, ICurrentUser currentUser, AuditTrail auditTrail)
    {
        _db = db;
        _currentUser = currentUser;
        _auditTrail = auditTrail;
    }

    public async Task<Result<CustomerProfileResponse>> HandleAsync(
        GetCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var customer = await _db.Customers
            .AsNoTracking()
            .Include(candidate => candidate.User)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);

        if (customer is null)
        {
            return Result<CustomerProfileResponse>.Failure(
                Error.NotFound("customer_not_found", "Customer profile was not found."));
        }

        var ownership = OwnershipChecks.EnsureOwner(_currentUser, customer.UserId, Permissions.CustomersRead);
        if (!ownership.IsSuccess)
        {
            return Result<CustomerProfileResponse>.Failure(ownership.Error);
        }

        var includeAdminFields = _currentUser.HasPermission(Permissions.CustomersManage);
        _auditTrail.Record(
            "customer_profile_viewed",
            nameof(Customer),
            customer.Id.ToString(),
            newValues: new
            {
                accessedBy = _currentUser.UserId,
                scope = includeAdminFields ? "administrator" : "limited",
            });
        await _db.SaveChangesAsync(cancellationToken);

        return Result<CustomerProfileResponse>.Success(
            CustomerResponseFactory.ToProfile(customer, includeAdminFields));
    }
}
