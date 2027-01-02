using System.Text.Json.Serialization;
using AppointMed.Api.Domain.Entities;

namespace AppointMed.Api.Features.Customers.Shared;

public sealed record CustomerProfileResponse(
    Guid Id,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? UserId,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? IsActive,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTime? PrivacyConsentAtUtc,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTime? CreatedAtUtc,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTime? UpdatedAtUtc);

public sealed record CustomerSummaryResponse(
    Guid Id,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? UserId,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? IsActive,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTime? CreatedAtUtc,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTime? UpdatedAtUtc);

public static class CustomerResponseFactory
{
    public static CustomerProfileResponse ToProfile(Customer customer, bool includeAdminFields) =>
        new(
            customer.Id,
            includeAdminFields ? customer.UserId : null,
            customer.User.Email ?? string.Empty,
            customer.User.FirstName,
            customer.User.LastName,
            customer.User.PhoneNumber,
            includeAdminFields ? customer.IsActive : null,
            includeAdminFields ? customer.User.PrivacyConsentAtUtc : null,
            includeAdminFields ? customer.CreatedAtUtc : null,
            includeAdminFields ? customer.UpdatedAtUtc : null);

    public static CustomerSummaryResponse ToSummary(Customer customer, bool includeAdminFields) =>
        new(
            customer.Id,
            includeAdminFields ? customer.UserId : null,
            customer.User.Email ?? string.Empty,
            customer.User.FirstName,
            customer.User.LastName,
            customer.User.PhoneNumber,
            includeAdminFields ? customer.IsActive : null,
            includeAdminFields ? customer.CreatedAtUtc : null,
            includeAdminFields ? customer.UpdatedAtUtc : null);
}
