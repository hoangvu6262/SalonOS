using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Catalogs;

public sealed class CatalogAccess(IAccessEvaluator evaluator)
{
    public Task<OperationResult<AccessSnapshot>> EvaluateViewAsync(
        Guid accountId, Guid organizationId, Guid? branchId, CancellationToken ct) =>
        evaluator.EvaluateAsync(new(accountId, organizationId, branchId,
            FeatureCodes.Catalogs, PermissionCodes.CatalogsView, ResourceScopeRequirement.Assignment), ct);

    public Task<OperationResult<AccessSnapshot>> EvaluateManageAsync(
        Guid accountId, Guid organizationId, CancellationToken ct) =>
        evaluator.EvaluateAsync(new(accountId, organizationId, null,
            FeatureCodes.Catalogs, PermissionCodes.CatalogsManage, ResourceScopeRequirement.Assignment), ct);
}
