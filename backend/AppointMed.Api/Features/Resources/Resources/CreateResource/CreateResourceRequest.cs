namespace AppointMed.Api.Features.Resources.Resources.CreateResource;

public sealed class CreateResourceRequest
{
    public Guid ResourceTypeId { get; init; }

    public string Name { get; init; } = string.Empty;

    public int Capacity { get; init; } = 1;
}
