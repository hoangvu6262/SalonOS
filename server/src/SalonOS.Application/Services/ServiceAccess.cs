using SalonOS.Application.Authorization;
using SalonOS.Domain.Authorization;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Services;

public sealed class ServiceAccess(IAccessEvaluator evaluator)
{
    public Task<OperationResult<AccessSnapshot>> CheckAsync(Guid account, Guid org, Guid? branch,
        string permission, CancellationToken ct) =>
        evaluator.EvaluateAsync(new(account, org, branch, FeatureCodes.Services, permission,
            ResourceScopeRequirement.Assignment), ct);

    public static bool Directory(AccessSnapshot access) =>
        access.EnabledFeatures.Contains(FeatureCodes.Employees) && access.Permissions.Contains(PermissionCodes.EmployeesView);
}
