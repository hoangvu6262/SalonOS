using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Appointments.ListUnassignedAppointments;

public sealed class ListUnassignedAppointmentsHandler(AppointmentAccess access, IAppointmentStore store)
{
    public async Task<OperationResult<IReadOnlyList<AppointmentSummary>>> HandleAsync(
        Guid accountId,
        ListUnassignedAppointmentsInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckAnyAsync(
            accountId,
            input.OrganizationId,
            input.BranchId,
            [PermissionCodes.AppointmentsTasksViewOrganization, PermissionCodes.AppointmentsTasksViewBranch],
            ct);
        if (!grant.IsSuccess)
            return OperationResult<IReadOnlyList<AppointmentSummary>>.Failure(grant.Error!);

        var zone = await store.GetBranchTimeZoneAsync(input.OrganizationId, input.BranchId, ct);
        if (zone is null)
            return OperationResult<IReadOnlyList<AppointmentSummary>>.Failure(AppointmentErrors.NotFound);

        DateTimeOffset? startUtc = null;
        DateTimeOffset? endUtc = null;
        if (input.FromDate.HasValue || input.ToDate.HasValue)
        {
            if (!input.FromDate.HasValue || !input.ToDate.HasValue)
                return OperationResult<IReadOnlyList<AppointmentSummary>>.Failure(AppointmentErrors.InvalidDateRange);

            var bounds = AppointmentWindowBounds.Resolve(
                input.FromDate.Value,
                input.ToDate.Value,
                zone,
                AppointmentWindowBounds.MaxListDays);
            if (!bounds.IsSuccess)
                return OperationResult<IReadOnlyList<AppointmentSummary>>.Failure(bounds.Error!);

            startUtc = bounds.Value.StartUtc;
            endUtc = bounds.Value.EndUtc;
        }

        var items = await store.ListUnassignedAsync(
            input.OrganizationId,
            input.BranchId,
            startUtc,
            endUtc,
            zone,
            ct);

        return OperationResult<IReadOnlyList<AppointmentSummary>>.Success(items);
    }
}
