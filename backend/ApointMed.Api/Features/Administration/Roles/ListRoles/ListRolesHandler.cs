using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Administration.Roles.ListRoles;

public sealed class ListRolesHandler
    : IRequestHandler<ListRolesRequest, Result<IReadOnlyList<RoleResponse>>>
{
    private readonly AppDbContext _db;

    public ListRolesHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<IReadOnlyList<RoleResponse>>> HandleAsync(
        ListRolesRequest request,
        CancellationToken cancellationToken)
    {
        var roles = await _db.Roles
            .AsNoTracking()
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);
        var rolePermissions = await _db.RolePermissions
            .AsNoTracking()
            .Join(
                _db.Permissions.AsNoTracking(),
                rolePermission => rolePermission.PermissionId,
                permission => permission.Id,
                (rolePermission, permission) => new { rolePermission.RoleId, Permission = permission })
            .ToListAsync(cancellationToken);
        var permissionsByRole = rolePermissions
            .GroupBy(link => link.RoleId)
            .ToDictionary(
                group => group.Key,
                group => group.Select(link => link.Permission).ToArray());

        var response = roles
            .Select(role => AdministrationResponseFactory.ToResponse(
                role,
                permissionsByRole.GetValueOrDefault(role.Id) ?? []))
            .ToArray();

        return Result<IReadOnlyList<RoleResponse>>.Success(response);
    }
}
