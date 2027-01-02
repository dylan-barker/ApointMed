using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Domain.Entities;

public sealed class IdempotencyRecord : AuditableEntity
{
    public Guid UserId { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public string Endpoint { get; set; } = string.Empty;

    public string IdempotencyKey { get; set; } = string.Empty;

    public string RequestHash { get; set; } = string.Empty;

    public int? ResponseStatusCode { get; set; }

    public string? ResponseBody { get; set; }

    public DateTime ExpiresAtUtc { get; set; }
}
