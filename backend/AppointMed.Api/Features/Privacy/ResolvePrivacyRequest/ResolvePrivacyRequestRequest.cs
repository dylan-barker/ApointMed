using System.Text.Json.Serialization;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Features.Privacy.ResolvePrivacyRequest;

public sealed record ResolvePrivacyRequestRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public PrivacyRequestStatus Status { get; init; }

    public string? Resolution { get; init; }
}
