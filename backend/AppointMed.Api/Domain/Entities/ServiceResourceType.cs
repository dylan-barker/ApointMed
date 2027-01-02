namespace AppointMed.Api.Domain.Entities;

public sealed class ServiceResourceType
{
    public Guid ServiceId { get; set; }

    public Service Service { get; set; } = null!;

    public Guid ResourceTypeId { get; set; }

    public ResourceType ResourceType { get; set; } = null!;
}
