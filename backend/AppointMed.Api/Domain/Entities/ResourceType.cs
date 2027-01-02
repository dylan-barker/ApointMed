namespace AppointMed.Api.Domain.Entities;

public sealed class ResourceType : AuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Resource> Resources { get; set; } = new List<Resource>();

    public ICollection<ServiceResourceType> Services { get; set; } = new List<ServiceResourceType>();
}
