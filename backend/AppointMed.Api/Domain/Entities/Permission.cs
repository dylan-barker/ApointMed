namespace AppointMed.Api.Domain.Entities;

public sealed class Permission : AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public ICollection<RolePermission> Roles { get; set; } = new List<RolePermission>();
}
