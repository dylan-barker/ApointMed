using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Common.Authorization;

public sealed class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated => UserId is not null;

    public Guid? UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirst(CustomClaimTypes.Subject)?.Value;
            return Guid.TryParse(value, out var userId) ? userId : null;
        }
    }

    public IReadOnlySet<string> Roles => GetClaimValues(CustomClaimTypes.Role);

    public IReadOnlySet<string> Permissions => GetClaimValues(CustomClaimTypes.Permission);

    public bool IsInRole(Role role) => Roles.Contains(role.ToString());

    public bool HasPermission(string permission) => Permissions.Contains(permission);

    private IReadOnlySet<string> GetClaimValues(string claimType) =>
        _httpContextAccessor.HttpContext?.User
            .FindAll(claimType)
            .Select(claim => claim.Value)
            .ToHashSet(StringComparer.Ordinal) ?? new HashSet<string>(StringComparer.Ordinal);
}
