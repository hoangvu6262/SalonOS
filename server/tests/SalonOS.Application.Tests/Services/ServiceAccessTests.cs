using SalonOS.Application.Authorization;
using SalonOS.Application.Services;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Services;

public sealed class ServiceAccessTests
{
    [Fact]
    public void RequiresEmployeeFeatureAndDirectoryPermission()
    {
        var access = new AccessSnapshot(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            new HashSet<string>(), new HashSet<string> { PermissionCodes.EmployeesView }, []);
        Assert.False(ServiceAccess.Directory(access));
        var enabled = access with { EnabledFeatures = new HashSet<string> { FeatureCodes.Employees } };
        Assert.True(ServiceAccess.Directory(enabled));
        Assert.False(ServiceAccess.Directory(enabled with { Permissions = new HashSet<string>() }));
    }
}
