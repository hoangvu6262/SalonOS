using SalonOS.Application.Authorization;
using SalonOS.Domain.Authorization;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Availability.SaveSchedule;

public sealed class SaveScheduleHandler(IAccessEvaluator evaluator, IScheduleStore store)
{
    public async Task<OperationResult<long>> HandleAsync(Guid account, Guid org, Guid branch, Guid employee,
        ScheduleEdit edit, CancellationToken ct)
    {
        var grant = await evaluator.EvaluateAsync(new(account, org, branch, FeatureCodes.Availability,
            PermissionCodes.AvailabilityManage, ResourceScopeRequirement.Assignment), ct);
        if (!grant.IsSuccess) return OperationResult<long>.Failure(grant.Error!);
        if (!grant.Value!.EnabledFeatures.Contains(FeatureCodes.Employees))
            return OperationResult<long>.Failure(AuthorizationErrors.FeatureDisabled);
        if (!edit.Valid()) return OperationResult<long>.Failure(ScheduleErrors.Invalid);
        return await store.SaveAsync(org, branch, employee, edit, ct);
    }
}
