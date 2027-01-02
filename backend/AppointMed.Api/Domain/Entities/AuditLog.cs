using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Domain.Entities;

public sealed class AuditLog : AuditableEntity
{
    public Guid? UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public string Action { get; set; } = string.Empty;

    public string EntityName { get; set; } = string.Empty;

    public string EntityId { get; set; } = string.Empty;

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public string? CorrelationId { get; set; }

    public string? IpAddress { get; set; }
}
