using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Authorization.ListMyBranches;

public sealed class ListMyBranchesHandler(IAccessSnapshotReader access, IMyBranchesReader reader)
{
    public async Task<OperationResult<IReadOnlyList<MemberBranch>>> HandleAsync(
        Guid accountId, Guid organizationId, CancellationToken ct)
    {
        var snapshot = await access.ReadAsync(accountId, organizationId, null, ct);
        if (snapshot is null)
            return OperationResult<IReadOnlyList<MemberBranch>>.Failure(AuthorizationErrors.ScopeNotFound);
        return OperationResult<IReadOnlyList<MemberBranch>>.Success(
            await reader.ReadAsync(organizationId, snapshot.MemberId, ct));
    }
}
