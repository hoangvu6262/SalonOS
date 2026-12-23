using SalonOS.Application.Authorization;
using SalonOS.Domain.Authorization;
using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Availability.ReadSchedule;

public sealed class ReadScheduleHandler(IAccessEvaluator evaluator, IScheduleStore store)
{
    public async Task<OperationResult<ScheduleView>> HandleAsync(Guid account, Guid org, Guid branch, DateOnly weekOf, CancellationToken ct)
    {
        var request = new AccessRequest(account, org, branch, FeatureCodes.Availability,
            PermissionCodes.AvailabilityViewBranch, ResourceScopeRequirement.Assignment);
        var grant = await evaluator.EvaluateAsync(request, ct);
        var own = grant.Error == AuthorizationErrors.PermissionDenied;
        if (own) grant = await evaluator.EvaluateAsync(request with { PermissionCode = PermissionCodes.AvailabilityViewOwn }, ct);
        if (!grant.IsSuccess) return OperationResult<ScheduleView>.Failure(grant.Error!);
        if (!grant.Value!.EnabledFeatures.Contains(FeatureCodes.Employees))
            return OperationResult<ScheduleView>.Failure(AuthorizationErrors.FeatureDisabled);
        if (weekOf == default || weekOf > DateOnly.MaxValue.AddDays(-6))
            return OperationResult<ScheduleView>.Failure(ScheduleErrors.Invalid);
        return OperationResult<ScheduleView>.Success(await store.ReadAsync(org, branch, weekOf, own ? grant.Value.MemberId : null, ct));
    }
}
