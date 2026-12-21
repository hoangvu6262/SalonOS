using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Authorization;
using SalonOS.Application.Customers;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Customers;

public sealed class CustomerHandlerTests
{
    private sealed class Reader(string grant) : IAccessSnapshotReader
    {
        public Task<AccessSnapshot?> ReadAsync(Guid accountId, Guid organizationId, Guid? branchId, CancellationToken ct) =>
            Task.FromResult<AccessSnapshot?>(new(accountId, organizationId, Guid.NewGuid(), branchId,
                new HashSet<string> { FeatureCodes.Customers }, new HashSet<string> { grant }, []));
    }

    [Theory]
    [InlineData(PermissionCodes.CustomersAdd, PermissionCodes.CustomersView)]
    [InlineData(PermissionCodes.CustomersView, PermissionCodes.CustomersAdd)]
    public async Task CustomerActionsAreIndependentAndDoNotGrantCatalogOrEmployeeAccess(string grant, string denied)
    {
        var access = new CustomerAccess(new AccessEvaluator(new Reader(grant)));
        var account = Guid.NewGuid();
        var org = Guid.NewGuid();
        var branch = Guid.NewGuid();
        var allowed = await access.CheckAsync(account, org, branch, grant, default);
        Assert.True(allowed.IsSuccess);
        Assert.False(allowed.Value!.Sources);
        Assert.False(allowed.Value.Employees);
        Assert.Equal(AuthorizationErrors.PermissionDenied, (await access.CheckAsync(account, org, branch, denied, default)).Error);
        Assert.Equal(AuthorizationErrors.ScopeNotFound, (await access.CheckAsync(account, org, Guid.Empty, grant, default)).Error);
    }
}
