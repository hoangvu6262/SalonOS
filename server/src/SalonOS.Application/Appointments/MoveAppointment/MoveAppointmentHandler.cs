using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments.MoveAppointment;

public sealed class MoveAppointmentHandler(AppointmentAccess access, AppointmentScheduler scheduler)
{
    public async Task<OperationResult<AppointmentView>> HandleAsync(
        Guid accountId,
        MoveAppointmentInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckAsync(
            accountId,
            input.OrganizationId,
            input.BranchId,
            PermissionCodes.AppointmentsTasksEdit,
            ct);
        if (!grant.IsSuccess)
            return OperationResult<AppointmentView>.Failure(grant.Error!);

        return await scheduler.MoveAsync(grant.Value!.MemberId, input, ct, accountId);
    }
}
