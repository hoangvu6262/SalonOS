using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Authorization.GetMyAccess;

public sealed class GetMyAccessHandler(IAccessSnapshotReader snapshots)
{
    public async Task<OperationResult<AccessSnapshot>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        Guid? branchId,
        CancellationToken cancellationToken)
    {
        var snapshot = await snapshots.ReadAsync(accountId, organizationId, branchId, cancellationToken);
        return snapshot is null
            ? OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.ScopeNotFound)
            : OperationResult<AccessSnapshot>.Success(snapshot);
    }
}
