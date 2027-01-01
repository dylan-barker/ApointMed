using ApointMed.Api.Domain.Enums;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Domain.Entities;

public sealed class PrivacyRequest : AuditableEntity
{
    public Guid UserId { get; set; }

    public ApplicationUser User { get; set; } = null!;

    public PrivacyRequestType Type { get; set; }

    public PrivacyRequestStatus Status { get; set; } = PrivacyRequestStatus.Received;

    public string? Resolution { get; set; }

    public DateTime? ResolvedAtUtc { get; set; }
}
