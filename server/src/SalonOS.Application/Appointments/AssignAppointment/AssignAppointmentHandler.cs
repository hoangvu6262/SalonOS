using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments.AssignAppointment;

public sealed class AssignAppointmentHandler(AppointmentAccess access, AppointmentScheduler scheduler)
{
    public async Task<OperationResult<AppointmentView>> HandleAsync(
        Guid accountId,
        AssignAppointmentInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckAsync(
            accountId,
            input.OrganizationId,
            input.BranchId,
            PermissionCodes.AppointmentsTasksAssign,
            ct);
        if (!grant.IsSuccess)
            return OperationResult<AppointmentView>.Failure(grant.Error!);

        if (input.Confirm && !grant.Value!.Permissions.Contains(PermissionCodes.AppointmentsTasksConfirm))
            return OperationResult<AppointmentView>.Failure(AuthorizationErrors.PermissionDenied);

        return await scheduler.AssignAsync(grant.Value!.MemberId, input, ct, accountId);
    }
}
