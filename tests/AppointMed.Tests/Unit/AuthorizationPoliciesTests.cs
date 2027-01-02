using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Xunit;

namespace AppointMed.Tests.Unit;

public class AuthorizationPoliciesTests
{
    [Fact]
    public void Configure_SetsFallbackPolicyToRequireAuthentication()
    {
        var options = new AuthorizationOptions();

        AuthorizationPoliciesExtensions.Configure(options);

        Assert.NotNull(options.FallbackPolicy);
        Assert.Contains(
            options.FallbackPolicy!.Requirements,
            requirement => requirement is DenyAnonymousAuthorizationRequirement);
    }

    [Fact]
    public void Configure_RegistersRolePolicies()
    {
        var options = new AuthorizationOptions();

        AuthorizationPoliciesExtensions.Configure(options);

        Assert.NotNull(options.GetPolicy(AuthorizationPolicies.Patient));
        Assert.NotNull(options.GetPolicy(AuthorizationPolicies.Doctor));
        Assert.NotNull(options.GetPolicy(AuthorizationPolicies.Administrator));
        Assert.NotNull(options.GetPolicy(AuthorizationPolicies.AuthenticatedUser));
    }

    [Fact]
    public void Configure_RegistersAPolicyForEveryPermission()
    {
        var options = new AuthorizationOptions();

        AuthorizationPoliciesExtensions.Configure(options);

        Assert.NotNull(options.GetPolicy(AuthorizationPolicies.Permission(Permissions.ProfileManageOwn)));
        Assert.NotNull(options.GetPolicy(AuthorizationPolicies.Permission(Permissions.UsersManage)));
        Assert.NotNull(options.GetPolicy(AuthorizationPolicies.Permission(Permissions.BookingsManageAssigned)));
    }
}
