using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Administration.Users.GetUser;

public sealed class GetUserHandler : IRequestHandler<GetUserRequest, Result<UserResponse>>
{
    private readonly AppDbContext _db;

    public GetUserHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<UserResponse>> HandleAsync(
        GetUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _db.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (user is null)
        {
            return Result<UserResponse>.Failure(
                Error.NotFound("user_not_found", "User account was not found."));
        }

        var roles = await _db.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == user.Id)
            .Join(
                _db.Roles.AsNoTracking(),
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => role.Name!)
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);

        return Result<UserResponse>.Success(
            AdministrationResponseFactory.ToResponse(user, roles));
    }
}
