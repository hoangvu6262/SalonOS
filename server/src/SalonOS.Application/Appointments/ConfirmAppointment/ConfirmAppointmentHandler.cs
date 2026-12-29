using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments.ConfirmAppointment;

public sealed class ConfirmAppointmentHandler(AppointmentAccess access, AppointmentScheduler scheduler)
{
    public async Task<OperationResult<AppointmentView>> HandleAsync(
        Guid accountId,
        ConfirmAppointmentInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckAsync(
            accountId,
            input.OrganizationId,
            input.BranchId,
            PermissionCodes.AppointmentsTasksConfirm,
            ct);
        if (!grant.IsSuccess)
            return OperationResult<AppointmentView>.Failure(grant.Error!);

        return await scheduler.ConfirmAsync(grant.Value!.MemberId, input, ct);
    }
}
