using SalonOS.Application.Abstractions.Features;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Features.ListFeatures;

public sealed class ListFeaturesHandler(IAccessEvaluator access, IFeatureStore features)
{
    public async Task<OperationResult<IReadOnlyList<FeatureView>>> HandleAsync(
        Guid actorAccountId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        var authorized = await access.EvaluateAsync(new(
            actorAccountId, organizationId, null, FeatureCodes.Administration,
            PermissionCodes.AdministrationManageFeatures, ResourceScopeRequirement.Assignment),
            cancellationToken);
        return authorized.IsSuccess
            ? OperationResult<IReadOnlyList<FeatureView>>.Success(
                await features.ListAsync(organizationId, cancellationToken))
            : OperationResult<IReadOnlyList<FeatureView>>.Failure(authorized.Error!);
    }
}
