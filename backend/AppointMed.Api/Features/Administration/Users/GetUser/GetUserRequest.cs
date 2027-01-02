using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Administration.Users.GetUser;

public sealed record GetUserRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }
}
