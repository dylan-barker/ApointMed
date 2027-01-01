using System.Text.Json.Serialization;

namespace ApointMed.Api.Features.Administration.Users.GetUser;

public sealed record GetUserRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }
}
