using System.Reflection;
using AppointMed.Api.Common.Authorization;
using Microsoft.AspNetCore.Authorization;

namespace AppointMed.Api.Infrastructure.Identity;

public static class AuthorizationPoliciesExtensions
{
    public static void Configure(AuthorizationOptions options)
    {
        options.AddPolicy(AuthorizationPolicies.AuthenticatedUser, policy =>
            policy.RequireAuthenticatedUser());

        options.AddPolicy(AuthorizationPolicies.Patient, policy =>
            policy.RequireAuthenticatedUser().RequireRole(Domain.Enums.Role.Patient.ToString()));

        options.AddPolicy(AuthorizationPolicies.Doctor, policy =>
            policy.RequireAuthenticatedUser().RequireRole(Domain.Enums.Role.Doctor.ToString()));

        options.AddPolicy(AuthorizationPolicies.Administrator, policy =>
            policy.RequireAuthenticatedUser().RequireRole(Domain.Enums.Role.Administrator.ToString()));

        var permissionNames = typeof(Permissions)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && !field.IsInitOnly && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!)
            .Distinct(StringComparer.Ordinal);

        foreach (var permission in permissionNames)
        {
            options.AddPolicy(AuthorizationPolicies.Permission(permission), policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(CustomClaimTypes.Permission, permission));
        }

        options.FallbackPolicy = new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .Build();
    }
}
