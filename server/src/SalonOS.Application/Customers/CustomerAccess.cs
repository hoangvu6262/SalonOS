using SalonOS.Application.Abstractions.Customers;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Customers;

public sealed class CustomerAccess(IAccessEvaluator evaluator)
{
    public async Task<OperationResult<CustomerScope>> CheckAsync(Guid account, Guid organization, Guid branch,
        string permission, CancellationToken ct)
    {
        if (branch == Guid.Empty) return OperationResult<CustomerScope>.Failure(AuthorizationErrors.ScopeNotFound);
        var access = await evaluator.EvaluateAsync(new(account, organization, branch, FeatureCodes.Customers,
            permission, ResourceScopeRequirement.Assignment), ct);
        return access.Map(x => new CustomerScope(organization, branch,
            x.EnabledFeatures.Contains(FeatureCodes.Catalogs) && x.Permissions.Contains(PermissionCodes.CatalogsView),
            x.EnabledFeatures.Contains(FeatureCodes.Employees)));
    }
}
