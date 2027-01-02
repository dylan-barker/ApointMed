using AppointMed.Api.Common.Results;

namespace AppointMed.Api.Common.Authorization;

public static class OwnershipChecks
{
    public const string UnauthorizedCode = "unauthorized";
    public const string ForbiddenCode = "forbidden";

    /// <summary>
    /// Allows access when the signed-in user owns the resource, or holds an explicit
    /// override permission such as an administrator permission.
    /// </summary>
    public static Result EnsureOwner(
        ICurrentUser currentUser,
        Guid ownerUserId,
        string? overridePermission = null)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return Result.Failure(Error.Unauthorized(UnauthorizedCode, "Authentication is required."));
        }

        if (currentUser.UserId == ownerUserId)
        {
            return Result.Success();
        }

        if (overridePermission is not null && currentUser.HasPermission(overridePermission))
        {
            return Result.Success();
        }

        return Result.Failure(Error.Forbidden(ForbiddenCode, "You may only access your own data."));
    }

    public static Result EnsurePermission(ICurrentUser currentUser, string permission)
    {
        if (!currentUser.IsAuthenticated)
        {
            return Result.Failure(Error.Unauthorized(UnauthorizedCode, "Authentication is required."));
        }

        return currentUser.HasPermission(permission)
            ? Result.Success()
            : Result.Failure(Error.Forbidden(ForbiddenCode, "You do not have permission to perform this action."));
    }
}
