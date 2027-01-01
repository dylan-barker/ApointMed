using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Administration.PermissionCatalog.ListPermissions;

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
