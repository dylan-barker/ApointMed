using System.Text.Json.Serialization;
using ApointMed.Api.Domain.Enums;

namespace ApointMed.Api.Features.Privacy.ResolvePrivacyRequest;

public sealed record ResolvePrivacyRequestRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public PrivacyRequestStatus Status { get; init; }

    public string? Resolution { get; init; }
}
