using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;

namespace SalonOS.Application.Appointments.CalendarAppointments;

public sealed class CalendarAppointmentsHandler(AppointmentAccess access, IAppointmentStore store)
{
    public async Task<OperationResult<CalendarAppointmentsResult>> HandleAsync(
        Guid accountId,
        CalendarAppointmentsInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckReadAsync(accountId, input.OrganizationId, input.BranchId, ct);
        if (!grant.IsSuccess)
            return OperationResult<CalendarAppointmentsResult>.Failure(grant.Error!);

        var statuses = AppointmentWindowBounds.NormalizeStatuses(input.Statuses);
        if (!statuses.IsSuccess)
            return OperationResult<CalendarAppointmentsResult>.Failure(statuses.Error!);

        var zone = await store.GetBranchTimeZoneAsync(input.OrganizationId, input.BranchId, ct);
        if (zone is null)
            return OperationResult<CalendarAppointmentsResult>.Failure(AppointmentErrors.NotFound);

        var bounds = AppointmentWindowBounds.Resolve(input.FromDate, input.ToDate, zone, AppointmentWindowBounds.MaxCalendarDays);
        if (!bounds.IsSuccess)
            return OperationResult<CalendarAppointmentsResult>.Failure(bounds.Error!);

        var ownMemberId = grant.Value!.OwnScopeOnly ? grant.Value.Snapshot.MemberId : (Guid?)null;
        var filter = new AppointmentListFilter(
            bounds.Value.StartUtc,
            bounds.Value.EndUtc,
            ownMemberId.HasValue ? null : input.EmployeeId,
            statuses.Value,
            !ownMemberId.HasValue && input.UnassignedOnly,
            input.IncludeCancelled);

        var result = await store.ListCalendarAsync(
            input.OrganizationId,
            input.BranchId,
            filter,
            ownMemberId,
            zone,
            ct);

        return OperationResult<CalendarAppointmentsResult>.Success(result);
    }
}
