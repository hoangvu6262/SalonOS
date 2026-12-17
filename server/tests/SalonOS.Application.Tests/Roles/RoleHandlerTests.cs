using SalonOS.Application.Abstractions.Roles;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Application.Roles.CreateRole;
using SalonOS.Domain.Authorization;
using Xunit;

namespace SalonOS.Application.Tests.Roles;

public sealed class RoleHandlerTests
{
    [Fact]
    public async Task CreateRoleRejectsPermissionGrantorDoesNotHold()
    {
        var snapshot = new AccessSnapshot(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null,
            new HashSet<string>(StringComparer.Ordinal) { FeatureCodes.Administration },
            new HashSet<string>(StringComparer.Ordinal)
            {
                PermissionCodes.AdministrationManageAccess,
                PermissionCodes.CustomersView
            },
            []);
        var store = new RecordingRoleMutationStore();
        var handler = new CreateRoleHandler(new StubAccessEvaluator(snapshot), store);

        var result = await handler.HandleAsync(new(
            snapshot.AccountId,
            snapshot.OrganizationId,
            "Payroll Clerk",
            [PermissionCodes.PayrollApprove],
            "trace"), default);

        Assert.Equal("authorization.cannot_grant_permission", result.Error!.Code);
        Assert.False(store.Called);
    }

    private sealed class StubAccessEvaluator(AccessSnapshot snapshot) : IAccessEvaluator
    {
        public Task<OperationResult<AccessSnapshot>> EvaluateAsync(
            AccessRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(OperationResult<AccessSnapshot>.Success(snapshot));
    }

    private sealed class RecordingRoleMutationStore : IRoleMutationStore
    {
        public bool Called { get; private set; }

        public Task<RoleStoreResult> CreateAsync(
            CreateRoleStoreCommand command, CancellationToken cancellationToken)
        {
            Called = true;
            return Task.FromResult(new RoleStoreResult(RoleStoreOutcome.Success, null));
        }

        public Task<RoleStoreResult> UpdateAsync(
            UpdateRoleStoreCommand command, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<RoleStoreResult> DisableAsync(
            DisableRoleStoreCommand command, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
