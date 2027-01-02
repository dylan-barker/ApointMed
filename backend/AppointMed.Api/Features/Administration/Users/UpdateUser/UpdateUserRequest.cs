using System.Text.Json.Serialization;

namespace AppointMed.Api.Features.Administration.Users.UpdateUser;

public sealed record UpdateUserRequest
{
    [JsonIgnore]
    public Guid Id { get; init; }

    public string Email { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public string? PhoneNumber { get; init; }

    public bool IsActive { get; init; } = true;
}
