using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Authorization;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Authorization;

public sealed class AccessEvaluatorTests
{
    [Fact]
    public async Task ApplicablePermissionsAreAccepted()
    {
        var snapshot = Snapshot(
            enabledFeatures: [FeatureCodes.Customers],
            permissions: [PermissionCodes.CustomersView, PermissionCodes.CustomersAdd]);
        var evaluator = new AccessEvaluator(new StubReader(snapshot));

        var result = await evaluator.EvaluateAsync(new(
            snapshot.AccountId,
            snapshot.OrganizationId,
            snapshot.BranchId,
            FeatureCodes.Customers,
            PermissionCodes.CustomersAdd,
            ResourceScopeRequirement.Assignment), default);

        Assert.True(result.IsSuccess);
        Assert.Same(snapshot, result.Value);
    }

    [Fact]
    public async Task DisabledFeatureWinsOverGrantedPermission()
    {
        var snapshot = Snapshot(
            enabledFeatures: [],
            permissions: [PermissionCodes.CustomersView]);

        var result = await new AccessEvaluator(new StubReader(snapshot)).EvaluateAsync(new(
            snapshot.AccountId,
            snapshot.OrganizationId,
            snapshot.BranchId,
            FeatureCodes.Customers,
            PermissionCodes.CustomersView,
            ResourceScopeRequirement.Assignment), default);

        Assert.Equal("authorization.feature_disabled", result.Error!.Code);
    }

    [Fact]
    public async Task OwnScopeDoesNotRevealAnotherMember()
    {
        var snapshot = Snapshot(
            enabledFeatures: [FeatureCodes.Timekeeping],
            permissions: [PermissionCodes.TimekeepingViewOwn]);

        var result = await new AccessEvaluator(new StubReader(snapshot)).EvaluateAsync(new(
            snapshot.AccountId,
            snapshot.OrganizationId,
            snapshot.BranchId,
            FeatureCodes.Timekeeping,
            PermissionCodes.TimekeepingViewOwn,
            ResourceScopeRequirement.OwnMember,
            Guid.NewGuid()), default);

        Assert.Equal("authorization.resource_not_found", result.Error!.Code);
    }

    [Fact]
    public async Task AdministrationDoesNotRequireFeatureSetting()
    {
        var snapshot = Snapshot(
            enabledFeatures: [],
            permissions: [PermissionCodes.AdministrationManageAccess],
            branchId: null);

        var result = await new AccessEvaluator(new StubReader(snapshot)).EvaluateAsync(new(
            snapshot.AccountId,
            snapshot.OrganizationId,
            null,
            FeatureCodes.Administration,
            PermissionCodes.AdministrationManageAccess,
            ResourceScopeRequirement.Assignment), default);

        Assert.True(result.IsSuccess);
    }

    private static AccessSnapshot Snapshot(
        IEnumerable<string> enabledFeatures,
        IEnumerable<string> permissions,
        Guid? branchId = default) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        branchId ?? Guid.NewGuid(),
        enabledFeatures.ToHashSet(StringComparer.Ordinal),
        permissions.ToHashSet(StringComparer.Ordinal),
        []);

    private sealed class StubReader(AccessSnapshot? snapshot) : IAccessSnapshotReader
    {
        public Task<AccessSnapshot?> ReadAsync(
            Guid accountId, Guid organizationId, Guid? branchId, CancellationToken cancellationToken) =>
            Task.FromResult(snapshot);
    }
}
