using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments.CheckAppointment;

public sealed class CheckAppointmentHandler(AppointmentAccess access, AppointmentScheduler scheduler)
{
    private static readonly string[] AllowedPermissions =
    [
        PermissionCodes.AppointmentsTasksCreate,
        PermissionCodes.AppointmentsTasksEdit,
        PermissionCodes.AppointmentsTasksAssign
    ];

    public async Task<OperationResult<CheckAppointmentResult>> HandleAsync(
        Guid accountId,
        CheckAppointmentInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckAnyAsync(accountId, input.OrganizationId, input.BranchId, AllowedPermissions, ct);
        if (!grant.IsSuccess)
            return OperationResult<CheckAppointmentResult>.Failure(grant.Error!);

        return await scheduler.CheckAsync(input, ct);
    }
}
