using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Authorization;

public sealed class AccessEvaluator(IAccessSnapshotReader snapshots) : IAccessEvaluator
{
    public async Task<OperationResult<AccessSnapshot>> EvaluateAsync(
        AccessRequest request,
        CancellationToken cancellationToken)
    {
        if (!FeatureCodes.All.Contains(request.FeatureCode) ||
            !PermissionCodes.All.Contains(request.PermissionCode) ||
            !request.PermissionCode.StartsWith(request.FeatureCode + ".", StringComparison.Ordinal))
            return OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.InvalidRequirement);

        var snapshot = await snapshots.ReadAsync(
            request.AccountId, request.OrganizationId, request.BranchId, cancellationToken);
        if (snapshot is null)
            return OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.ScopeNotFound);

        if (request.FeatureCode != FeatureCodes.Administration &&
            !snapshot.EnabledFeatures.Contains(request.FeatureCode))
            return OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.FeatureDisabled);

        if (!snapshot.Permissions.Contains(request.PermissionCode))
            return OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.PermissionDenied);

        if ((request.ScopeRequirement is ResourceScopeRequirement.OwnMember or
                ResourceScopeRequirement.AssignedMember) &&
            (request.ResourceMemberId is null || request.ResourceMemberId != snapshot.MemberId))
            return OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.ResourceNotFound);

        return OperationResult<AccessSnapshot>.Success(snapshot);
    }
}
