using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments.GetAppointment;

public sealed class GetAppointmentHandler(AppointmentAccess access, IAppointmentStore store)
{
    public async Task<OperationResult<AppointmentView>> HandleAsync(
        Guid accountId,
        Guid organizationId,
        Guid branchId,
        Guid appointmentId,
        CancellationToken ct)
    {
        var grant = await access.CheckReadAsync(accountId, organizationId, branchId, ct);
        if (!grant.IsSuccess)
            return OperationResult<AppointmentView>.Failure(grant.Error!);

        var ownMemberId = grant.Value!.OwnScopeOnly ? grant.Value.Snapshot.MemberId : (Guid?)null;
        var found = await store.GetByIdAsync(organizationId, branchId, appointmentId, ownMemberId, ct);
        if (found is not null && (!grant.Value.Snapshot.EnabledFeatures.Contains(FeatureCodes.Catalogs)
            || !grant.Value.Snapshot.Permissions.Contains(PermissionCodes.CatalogsView)))
            found = found with { BookingSourceId = null };
        return found is null
            ? OperationResult<AppointmentView>.Failure(AppointmentErrors.NotFound)
            : OperationResult<AppointmentView>.Success(found);
    }
}
