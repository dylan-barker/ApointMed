using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Search;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Customers.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Customers.SearchCustomers;

public sealed class SearchCustomersHandler
    : IRequestHandler<SearchCustomersRequest, Result<PagedResult<CustomerSummaryResponse>>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly AuditTrail _auditTrail;

    public SearchCustomersHandler(AppDbContext db, ICurrentUser currentUser, AuditTrail auditTrail)
    {
        _db = db;
        _currentUser = currentUser;
        _auditTrail = auditTrail;
    }

    public async Task<Result<PagedResult<CustomerSummaryResponse>>> HandleAsync(
        SearchCustomersRequest request,
        CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var query = _db.Customers
            .AsNoTracking()
            .Include(customer => customer.User)
            .AsQueryable();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(customer =>
                EF.Functions.ILike(customer.User.FirstName, pattern) ||
                EF.Functions.ILike(customer.User.LastName, pattern) ||
                EF.Functions.ILike(customer.User.Email!, pattern) ||
                (customer.User.PhoneNumber != null && EF.Functions.ILike(customer.User.PhoneNumber, pattern)));
        }

        if (request.IsActive is not null)
        {
            query = query.Where(customer => customer.IsActive == request.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var customers = await query
            .OrderBy(customer => customer.User.LastName)
            .ThenBy(customer => customer.User.FirstName)
            .ThenBy(customer => customer.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var includeAdminFields = _currentUser.HasPermission(Permissions.CustomersManage);
        var items = customers
            .Select(customer => CustomerResponseFactory.ToSummary(customer, includeAdminFields))
            .ToArray();

        _auditTrail.Record(
            "customer_search_performed",
            nameof(Customer),
            "search",
            newValues: new
            {
                search,
                isActive = request.IsActive,
                page = request.NormalizedPage,
                pageSize = request.NormalizedPageSize,
                resultCount = items.Length,
                customerIds = items.Select(item => item.Id).ToArray(),
            });
        await _db.SaveChangesAsync(cancellationToken);

        return Result<PagedResult<CustomerSummaryResponse>>.Success(
            new PagedResult<CustomerSummaryResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
