using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Administration.Roles.UpdateRolePermissions;

public sealed record UpdateRolePermissionsRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public IReadOnlyList<string> Permissions { get; init; } = [];
}
