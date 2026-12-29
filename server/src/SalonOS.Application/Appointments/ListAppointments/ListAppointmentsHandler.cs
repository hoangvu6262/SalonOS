using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;

namespace SalonOS.Application.Appointments.ListAppointments;

public sealed class ListAppointmentsHandler(AppointmentAccess access, IAppointmentStore store)
{
    public async Task<OperationResult<PagedAppointmentsResult>> HandleAsync(
        Guid accountId,
        ListAppointmentsInput input,
        CancellationToken ct)
    {
        var grant = await access.CheckReadAsync(accountId, input.OrganizationId, input.BranchId, ct);
        if (!grant.IsSuccess)
            return OperationResult<PagedAppointmentsResult>.Failure(grant.Error!);

        var page = input.Page <= 0 ? 1 : input.Page;
        var pageSize = input.PageSize <= 0 ? AppointmentWindowBounds.DefaultPageSize : input.PageSize;
        if (pageSize > AppointmentWindowBounds.MaxPageSize)
            return OperationResult<PagedAppointmentsResult>.Failure(
                AppointmentErrors.Validation("pageSize", "Page size exceeds the maximum allowed value."));

        var statuses = AppointmentWindowBounds.NormalizeStatuses(input.Statuses);
        if (!statuses.IsSuccess)
            return OperationResult<PagedAppointmentsResult>.Failure(statuses.Error!);

        var zone = await store.GetBranchTimeZoneAsync(input.OrganizationId, input.BranchId, ct);
        if (zone is null)
            return OperationResult<PagedAppointmentsResult>.Failure(AppointmentErrors.NotFound);

        var bounds = AppointmentWindowBounds.Resolve(input.FromDate, input.ToDate, zone, AppointmentWindowBounds.MaxListDays);
        if (!bounds.IsSuccess)
            return OperationResult<PagedAppointmentsResult>.Failure(bounds.Error!);

        var ownMemberId = grant.Value!.OwnScopeOnly ? grant.Value.Snapshot.MemberId : (Guid?)null;
        var filter = new AppointmentListFilter(
            bounds.Value.StartUtc,
            bounds.Value.EndUtc,
            ownMemberId.HasValue ? null : input.EmployeeId,
            statuses.Value,
            !ownMemberId.HasValue && input.UnassignedOnly,
            input.IncludeCancelled);

        var result = await store.ListAsync(
            input.OrganizationId,
            input.BranchId,
            filter,
            ownMemberId,
            page,
            pageSize,
            zone,
            ct);

        return OperationResult<PagedAppointmentsResult>.Success(result);
    }
}
