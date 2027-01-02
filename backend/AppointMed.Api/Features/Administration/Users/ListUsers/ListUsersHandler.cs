using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Search;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Administration.Users.ListUsers;

public sealed class ListUsersHandler
    : IRequestHandler<ListUsersRequest, Result<PagedResult<UserResponse>>>
{
    private readonly AppDbContext _db;

    public ListUsersHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<PagedResult<UserResponse>>> HandleAsync(
        ListUsersRequest request,
        CancellationToken cancellationToken)
    {
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim();
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (search is not null)
        {
            var pattern = SearchPattern.Contains(search);
            query = query.Where(user =>
                EF.Functions.ILike(user.FirstName, pattern) ||
                EF.Functions.ILike(user.LastName, pattern) ||
                EF.Functions.ILike(user.Email!, pattern) ||
                (user.PhoneNumber != null && EF.Functions.ILike(user.PhoneNumber, pattern)));
        }

        if (request.Role is not null)
        {
            var roleName = request.Role.Value.ToString();
            query = query.Where(user => _db.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _db.Roles.Any(role => role.Id == userRole.RoleId && role.Name == roleName)));
        }

        if (request.IsActive is not null)
        {
            query = query.Where(user => user.IsActive == request.IsActive.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var users = await query
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ThenBy(user => user.Id)
            .Skip(request.Skip)
            .Take(request.NormalizedPageSize)
            .ToListAsync(cancellationToken);

        var userIds = users.Select(user => user.Id).ToArray();
        var roleAssignments = await _db.UserRoles
            .AsNoTracking()
            .Where(userRole => userIds.Contains(userRole.UserId))
            .Join(
                _db.Roles.AsNoTracking(),
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => new { userRole.UserId, RoleName = role.Name! })
            .ToListAsync(cancellationToken);
        var rolesByUser = roleAssignments
            .GroupBy(assignment => assignment.UserId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group
                    .Select(assignment => assignment.RoleName)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray());

        var items = users
            .Select(user => AdministrationResponseFactory.ToResponse(
                user,
                rolesByUser.GetValueOrDefault(user.Id) ?? []))
            .ToArray();

        return Result<PagedResult<UserResponse>>.Success(
            new PagedResult<UserResponse>(
                items,
                request.NormalizedPage,
                request.NormalizedPageSize,
                totalCount));
    }
}
