using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Identity;
using Xunit;

namespace AppointMed.Tests.Unit;

public class OwnershipChecksTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    [Fact]
    public void EnsureOwner_AllowsTheOwner()
    {
        var user = new FakeCurrentUser(OwnerId);

        var result = OwnershipChecks.EnsureOwner(user, OwnerId);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void EnsureOwner_AllowsAnotherUserWithOverridePermission()
    {
        var user = new FakeCurrentUser(Guid.NewGuid(), permissions: [Permissions.UsersManage]);

        var result = OwnershipChecks.EnsureOwner(user, OwnerId, Permissions.UsersManage);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void EnsureOwner_ForbidsAnotherUserWithoutOverridePermission()
    {
        var user = new FakeCurrentUser(Guid.NewGuid(), permissions: [Permissions.ProfileManageOwn]);

        var result = OwnershipChecks.EnsureOwner(user, OwnerId, Permissions.UsersManage);

        Assert.False(result.IsSuccess);
        Assert.Equal("forbidden", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public void EnsureOwner_ReturnsUnauthorizedForAnonymousUser()
    {
        var result = OwnershipChecks.EnsureOwner(new FakeCurrentUser(null), OwnerId);

        Assert.False(result.IsSuccess);
        Assert.Equal("unauthorized", result.Error.Code);
        Assert.Equal(ErrorType.Unauthorized, result.Error.Type);
    }

    [Fact]
    public void EnsurePermission_RequiresThePermission()
    {
        var allowed = new FakeCurrentUser(OwnerId, permissions: [Permissions.ProfileManageOwn]);
        var denied = new FakeCurrentUser(OwnerId, permissions: [Permissions.BookingsReadOwn]);

        Assert.True(OwnershipChecks.EnsurePermission(allowed, Permissions.ProfileManageOwn).IsSuccess);
        var result = OwnershipChecks.EnsurePermission(denied, Permissions.ProfileManageOwn);
        Assert.False(result.IsSuccess);
        Assert.Equal("forbidden", result.Error.Code);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    private sealed class FakeCurrentUser : ICurrentUser
    {
        public FakeCurrentUser(Guid? userId, IEnumerable<string>? permissions = null, IEnumerable<Role>? roles = null)
        {
            UserId = userId;
            Permissions = (permissions ?? []).ToHashSet(StringComparer.Ordinal);
            Roles = (roles ?? []).Select(role => role.ToString()).ToHashSet(StringComparer.Ordinal);
        }

        public bool IsAuthenticated => UserId is not null;

        public Guid? UserId { get; }

        public IReadOnlySet<string> Roles { get; }

        public IReadOnlySet<string> Permissions { get; }

        public bool IsInRole(Role role) => Roles.Contains(role.ToString());

        public bool HasPermission(string permission) => Permissions.Contains(permission);
    }
}
