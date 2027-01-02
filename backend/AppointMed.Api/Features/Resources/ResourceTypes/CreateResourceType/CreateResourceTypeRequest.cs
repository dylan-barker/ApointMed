namespace AppointMed.Api.Features.Resources.ResourceTypes.CreateResourceType;

public sealed class CreateResourceTypeRequest
{
    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }
}
