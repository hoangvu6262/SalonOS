using SalonOS.Application.Authorization;
using SalonOS.Domain.Authorization;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Availability.CheckVisit;

public sealed class CheckVisitHandler(IAccessEvaluator evaluator, VisitQuery visits)
{
    public async Task<OperationResult<VisitResult>> HandleAsync(Guid account, VisitInput input, CancellationToken ct)
    {
        var grant = await evaluator.EvaluateAsync(new(account, input.OrganizationId, input.BranchId,
            FeatureCodes.Availability, PermissionCodes.AvailabilityViewBranch, ResourceScopeRequirement.Assignment), ct);
        if (!grant.IsSuccess) return OperationResult<VisitResult>.Failure(grant.Error!);
        if (!grant.Value!.EnabledFeatures.Contains(FeatureCodes.Services) ||
            !grant.Value.EnabledFeatures.Contains(FeatureCodes.Employees))
            return OperationResult<VisitResult>.Failure(AuthorizationErrors.FeatureDisabled);
        if (!grant.Value.Permissions.Contains(PermissionCodes.ServicesView))
            return OperationResult<VisitResult>.Failure(AuthorizationErrors.PermissionDenied);
        return await visits.CheckAsync(input, null, ct);
    }
}
