using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Identity;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Administration.Roles.UpdateRolePermissions;

public sealed class UpdateRolePermissionsHandler
    : IRequestHandler<UpdateRolePermissionsRequest, Result<RoleResponse>>
{
    private readonly AppDbContext _db;
    private readonly AuditTrail _auditTrail;

    public UpdateRolePermissionsHandler(AppDbContext db, AuditTrail auditTrail)
    {
        _db = db;
        _auditTrail = auditTrail;
    }

    public async Task<Result<RoleResponse>> HandleAsync(
        UpdateRolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        var role = await _db.Roles.SingleOrDefaultAsync(
            candidate => candidate.Id == request.Id,
            cancellationToken);
        if (role is null)
        {
            return Result<RoleResponse>.Failure(
                Error.NotFound("role_not_found", "Role was not found."));
        }

        var requestedNames = request.Permissions
            .Select(name => name.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var permissions = await _db.Permissions
            .Where(permission => requestedNames.Contains(permission.Name))
            .ToListAsync(cancellationToken);
        if (permissions.Count != requestedNames.Length)
        {
            return Result<RoleResponse>.Failure(
                Error.Validation(
                    ValidationErrorCodes.ValidationFailed,
                    "One or more validation errors occurred.",
                    new Dictionary<string, string[]>
                    {
                        ["permissions"] = ["One or more permissions were not found."],
                    }));
        }

        if (role.Name == Role.Administrator.ToString() &&
            (!requestedNames.Contains(Permissions.UsersManage) || !requestedNames.Contains(Permissions.RolesManage)))
        {
            return Result<RoleResponse>.Failure(
                Error.Conflict(
                    "administrator_role_requires_core_permissions",
                    "The Administrator role must keep user and role management permissions."));
        }

        var existingLinks = await _db.RolePermissions
            .Where(link => link.RoleId == role.Id)
            .ToListAsync(cancellationToken);
        var oldPermissionIds = existingLinks.Select(link => link.PermissionId).ToArray();
        var oldPermissions = await _db.Permissions
            .AsNoTracking()
            .Where(permission => oldPermissionIds.Contains(permission.Id))
            .Select(permission => permission.Name)
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        var desiredPermissionIds = permissions.Select(permission => permission.Id).ToHashSet();
        foreach (var link in existingLinks.Where(link => !desiredPermissionIds.Contains(link.PermissionId)))
        {
            _db.RolePermissions.Remove(link);
        }

        var existingPermissionIds = existingLinks.Select(link => link.PermissionId).ToHashSet();
        foreach (var permission in permissions.Where(permission => !existingPermissionIds.Contains(permission.Id)))
        {
            _db.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permission.Id,
            });
        }

        _auditTrail.Record(
            "role_permissions_updated",
            nameof(ApplicationRole),
            role.Id.ToString(),
            new { permissions = oldPermissions },
            new { permissions = permissions.Select(permission => permission.Name).OrderBy(name => name).ToArray() });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<RoleResponse>.Success(
            AdministrationResponseFactory.ToResponse(role, permissions));
    }
}
