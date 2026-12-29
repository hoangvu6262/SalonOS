using SalonOS.Application.Abstractions.Authorization;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments;

public sealed record AppointmentGrant(AccessSnapshot Snapshot, bool OwnScopeOnly);

public sealed class AppointmentAccess(IAccessEvaluator evaluator)
{
    private static readonly string[] RequiredFeatures =
    [
        FeatureCodes.AppointmentsTasks,
        FeatureCodes.Customers,
        FeatureCodes.Services,
        FeatureCodes.Availability,
        FeatureCodes.Employees
    ];

    public async Task<OperationResult<AccessSnapshot>> CheckAsync(
        Guid accountId,
        Guid organizationId,
        Guid branchId,
        string permission,
        CancellationToken ct)
    {
        if (branchId == Guid.Empty)
            return OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.ScopeNotFound);

        var result = await evaluator.EvaluateAsync(
            new AccessRequest(
                accountId,
                organizationId,
                branchId,
                FeatureCodes.AppointmentsTasks,
                permission,
                ResourceScopeRequirement.Assignment),
            ct);

        if (!result.IsSuccess)
            return result;

        foreach (var feature in RequiredFeatures)
        {
            if (!result.Value!.EnabledFeatures.Contains(feature))
                return OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.FeatureDisabled);
        }

        return result;
    }

    public async Task<OperationResult<AccessSnapshot>> CheckAnyAsync(
        Guid accountId,
        Guid organizationId,
        Guid branchId,
        IReadOnlyList<string> permissions,
        CancellationToken ct)
    {
        OperationResult<AccessSnapshot>? last = null;
        foreach (var permission in permissions)
        {
            last = await CheckAsync(accountId, organizationId, branchId, permission, ct);
            if (last.IsSuccess || last.Error != AuthorizationErrors.PermissionDenied)
                return last;
        }

        return last ?? OperationResult<AccessSnapshot>.Failure(AuthorizationErrors.PermissionDenied);
    }

    public async Task<OperationResult<AppointmentGrant>> CheckReadAsync(
        Guid accountId,
        Guid organizationId,
        Guid branchId,
        CancellationToken ct)
    {
        var orgOrBranch = await CheckAnyAsync(
            accountId,
            organizationId,
            branchId,
            [PermissionCodes.AppointmentsTasksViewOrganization, PermissionCodes.AppointmentsTasksViewBranch],
            ct);

        if (orgOrBranch.IsSuccess)
            return OperationResult<AppointmentGrant>.Success(new(orgOrBranch.Value!, false));

        if (orgOrBranch.Error != AuthorizationErrors.PermissionDenied)
            return OperationResult<AppointmentGrant>.Failure(orgOrBranch.Error!);

        var own = await CheckAsync(accountId, organizationId, branchId, PermissionCodes.AppointmentsTasksViewOwn, ct);
        return own.Map(snapshot => new AppointmentGrant(snapshot, true));
    }
}
