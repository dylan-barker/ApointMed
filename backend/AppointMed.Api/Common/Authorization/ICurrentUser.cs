using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Common.Authorization;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    Guid? UserId { get; }

    IReadOnlySet<string> Roles { get; }

    IReadOnlySet<string> Permissions { get; }

    bool IsInRole(Role role);

    bool HasPermission(string permission);
}
