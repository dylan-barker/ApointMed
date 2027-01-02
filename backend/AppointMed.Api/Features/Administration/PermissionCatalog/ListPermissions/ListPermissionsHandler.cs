using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Administration.PermissionCatalog.ListPermissions;

public sealed class ListPermissionsHandler
    : IRequestHandler<ListPermissionsRequest, Result<IReadOnlyList<PermissionResponse>>>
{
    private readonly AppDbContext _db;

    public ListPermissionsHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<IReadOnlyList<PermissionResponse>>> HandleAsync(
        ListPermissionsRequest request,
        CancellationToken cancellationToken)
    {
        var permissions = await _db.Permissions
            .AsNoTracking()
            .OrderBy(permission => permission.Name)
            .Select(permission => new PermissionResponse(permission.Name, permission.Description))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<PermissionResponse>>.Success(permissions);
    }
}
