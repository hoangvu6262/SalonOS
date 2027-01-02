using SalonOS.Application.Appointments;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.CompletedWork;

public sealed class WorkAccess(AppointmentAccess access)
{
    public async Task<OperationResult<WorkGrant>> CheckAsync(
        Guid accountId, WorkKey key, bool managerRequired, CancellationToken ct)
    {
        var read = await access.CheckReadAsync(accountId, key.OrganizationId, key.BranchId, ct);
        if (!read.IsSuccess) return OperationResult<WorkGrant>.Failure(read.Error!);

        var snapshot = read.Value!.Snapshot;
        if (!snapshot.EnabledFeatures.Contains(FeatureCodes.Catalogs))
            return OperationResult<WorkGrant>.Failure(AuthorizationErrors.FeatureDisabled);

        var manager = !read.Value.OwnScopeOnly && snapshot.Permissions.Contains(PermissionCodes.AppointmentsTasksEdit);
        if (!snapshot.Permissions.Contains(PermissionCodes.CatalogsView)
            || !snapshot.Permissions.Contains(PermissionCodes.AppointmentsTasksUpdateAssignedTask)
            || (managerRequired && !manager))
            return OperationResult<WorkGrant>.Failure(AuthorizationErrors.PermissionDenied);
        return OperationResult<WorkGrant>.Success(new(snapshot.MemberId, manager));
    }
}
