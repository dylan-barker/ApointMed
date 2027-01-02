namespace AppointMed.Api.Domain.Entities;

public sealed class Resource : AuditableEntity
{
    public Guid ResourceTypeId { get; set; }

    public ResourceType ResourceType { get; set; } = null!;

    public string Name { get; set; } = string.Empty;

    public int Capacity { get; set; } = 1;

    public bool IsActive { get; set; } = true;

    public ICollection<BookingResource> BookingResources { get; set; } = new List<BookingResource>();
}
