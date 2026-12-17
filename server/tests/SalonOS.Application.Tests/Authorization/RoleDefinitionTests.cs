using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Authorization;

public sealed class RoleDefinitionTests
{
    [Fact]
    public void RoleRejectsBlankNameAndUnknownPermission()
    {
        Assert.Throws<ArgumentException>(() =>
            RoleDefinition.Create(Guid.NewGuid(), " ", [PermissionCodes.CustomersView]));
        Assert.Throws<ArgumentException>(() =>
            RoleDefinition.Create(Guid.NewGuid(), "Reception", ["unknown.action"]));
    }

    [Fact]
    public void RoleNormalizesNameAndDuplicatePermissions()
    {
        var role = RoleDefinition.Create(Guid.NewGuid(), "  Reception  ",
            [PermissionCodes.CustomersView, PermissionCodes.CustomersView]);

        Assert.Equal("Reception", role.Name);
        Assert.Single(role.Permissions);
    }

    [Fact]
    public void BranchScopeRequiresBranchId()
    {
        Assert.Throws<ArgumentException>(() => RoleAssignmentScope.Branch(Guid.Empty));
        Assert.Null(RoleAssignmentScope.Organization.BranchId);
    }
}
