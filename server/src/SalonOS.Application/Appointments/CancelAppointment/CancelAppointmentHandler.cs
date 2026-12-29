using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments.CancelAppointment;

public sealed class CancelAppointmentHandler(AppointmentAccess access, AppointmentScheduler scheduler)
{
    public async Task<OperationResult<AppointmentView>> HandleAsync(
        Guid accountId,
        CancelAppointmentInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckAsync(
            accountId,
            input.OrganizationId,
            input.BranchId,
            PermissionCodes.AppointmentsTasksCancel,
            ct);
        if (!grant.IsSuccess)
            return OperationResult<AppointmentView>.Failure(grant.Error!);

        return await scheduler.CancelAsync(grant.Value!.MemberId, input, ct);
    }
}
