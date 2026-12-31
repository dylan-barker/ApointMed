using ApointMed.Api.Domain;
using ApointMed.Api.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ApointMed.Api.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>, IAuditableEntity
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAtUtc { get; set; }

    public DateTime? PrivacyConsentAtUtc { get; set; }

    public string? PrivacyConsentVersion { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public Customer? Customer { get; set; }

    public Doctor? Doctor { get; set; }
}
