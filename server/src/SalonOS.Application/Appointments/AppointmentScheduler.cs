using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Availability.CheckVisit;
using SalonOS.Application.Common;
using SalonOS.Application.CompletedWork;
using SalonOS.Domain.Appointments;
using SalonOS.Domain.Availability;

namespace SalonOS.Application.Appointments;

public sealed class AppointmentScheduler(
    IAppointmentStore store,
    VisitQuery visits,
    TimeProvider clock,
    AppointmentOptions options,
    WorkSchedule? pendingWork = null)
{
    public async Task<OperationResult<CheckAppointmentResult>> CheckAsync(
        CheckAppointmentInput input,
        CancellationToken ct)
    {
        var resolved = await ResolveCandidateInspectionAsync(
            input.OrganizationId,
            input.BranchId,
            input.LocalStart,
            input.LocalEnd,
            input.ServiceIds,
            input.EmployeeId,
            null,
            ct);
        if (!resolved.IsSuccess)
            return OperationResult<CheckAppointmentResult>.Failure(resolved.Error!);

        var (visit, zone) = resolved.Value!;
        var clusterItems = await store.LoadOverlapClusterReadOnlyAsync(
            input.OrganizationId,
            input.BranchId,
            visit.Window.StartUtc,
            visit.Window.CleanupEndUtc,
            ct);

        var cluster = await BuildReservedSlotsAsync(input.OrganizationId, input.BranchId, clusterItems, zone, ct);
        var probeId = input.ExcludeAppointmentId ?? Guid.NewGuid();

        var availableIds = new List<Guid>(visit.EmployeeIds.Length);
        var unavailableReasons = new Dictionary<Guid, string>();

        foreach (var employeeId in visit.EmployeeIds)
        {
            var candidate = new ReservedSlot(probeId, employeeId, visit.Window.StartUtc, visit.Window.CleanupEndUtc, [employeeId]);
            var outcome = PlaceAllocator.Evaluate(cluster, candidate, input.ExcludeAppointmentId, options.MaxUnassignedCluster);
            if (outcome == AllocationOutcome.ClusterTooLarge)
                return OperationResult<CheckAppointmentResult>.Failure(AppointmentErrors.CapacityCheckTooLarge);
            if (outcome == AllocationOutcome.Allowed)
            {
                availableIds.Add(employeeId);
            }
            else
            {
                unavailableReasons[employeeId] = outcome == AllocationOutcome.SlotUnavailable
                    ? UnavailableEmployeeReason.SlotConflict
                    : UnavailableEmployeeReason.HoldConflict;
            }
        }

        foreach (var staff in visit.Staff)
        {
            if (input.EmployeeId.HasValue && input.EmployeeId.Value != staff.Id)
                continue;
            if (availableIds.Contains(staff.Id) || unavailableReasons.ContainsKey(staff.Id))
                continue;

            var qualified = input.ServiceIds.All(id => staff.Services.Contains(id));
            unavailableReasons[staff.Id] = qualified
                ? UnavailableEmployeeReason.OutsideWorkingHours
                : UnavailableEmployeeReason.NotQualified;
        }

        var unassignedCandidate = new ReservedSlot(probeId, null, visit.Window.StartUtc, visit.Window.CleanupEndUtc, visit.EmployeeIds);
        var unassignedOutcome = PlaceAllocator.Evaluate(cluster, unassignedCandidate, input.ExcludeAppointmentId, options.MaxUnassignedCluster);
        if (unassignedOutcome == AllocationOutcome.ClusterTooLarge)
            return OperationResult<CheckAppointmentResult>.Failure(AppointmentErrors.CapacityCheckTooLarge);

        var allOptionIds = availableIds.Concat(unavailableReasons.Keys).Distinct().ToArray();
        var allOptions = allOptionIds.Length > 0
            ? await store.GetEmployeeOptionsAsync(input.OrganizationId, allOptionIds, ct)
            : Array.Empty<AppointmentEmployeeOption>();

        var availableSet = availableIds.ToHashSet();
        var eligibleOptions = allOptions.Where(o => availableSet.Contains(o.Id)).ToArray();
        var unavailableOptions = allOptions
            .Where(o => unavailableReasons.ContainsKey(o.Id))
            .Select(o => new UnavailableEmployeeOption(o.Id, o.Code, o.FullName, unavailableReasons[o.Id]))
            .ToArray();

        return OperationResult<CheckAppointmentResult>.Success(
            new(eligibleOptions, unassignedOutcome == AllocationOutcome.Allowed, visit.Window, unavailableOptions));
    }

    public async Task<OperationResult<AppointmentView>> CreateAsync(
        ScheduleCreateCommand command,
        CancellationToken ct)
    {
        if (command.RequestId == Guid.Empty)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.Validation("requestId", "RequestId is required."));

        var notes = NormalizeOptional(command.Notes);
        if (notes is not null && notes.Length > options.MaxNotesLength)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.Validation("notes", "Notes exceed maximum length."));

        var initialStatus = AppointmentTransitions.ForCreate(command.EmployeeId, command.Confirm);
        if (initialStatus is null)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.InvalidStatus);

        return await store.ExecuteBranchLockedAsync(command.OrganizationId, command.BranchId, async tx =>
        {
            var existing = await tx.FindByRequestIdAsync(command.OrganizationId, command.BranchId, command.RequestId, ct);
            if (existing is not null)
                return OperationResult<AppointmentView>.Success(existing);

            var resolved = await ResolveCandidateAsync(
                command.OrganizationId,
                command.BranchId,
                command.LocalStart,
                command.LocalEnd,
                command.ServiceIds,
                command.EmployeeId,
                null,
                ct);
            if (!resolved.IsSuccess)
                return OperationResult<AppointmentView>.Failure(resolved.Error!);

            var (visit, zone) = resolved.Value!;
            if (command.EmployeeId is { } named && !visit.EmployeeIds.Contains(named))
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.EmployeeUnavailable);

            var clusterItems = await tx.LoadOverlapClusterAsync(
                command.OrganizationId,
                command.BranchId,
                visit.Window.StartUtc,
                visit.Window.CleanupEndUtc,
                ct);

            var cluster = await BuildReservedSlotsAsync(command.OrganizationId, command.BranchId, clusterItems, zone, ct);
            var appointmentId = Guid.NewGuid();
            var candidate = new ReservedSlot(appointmentId, command.EmployeeId, visit.Window.StartUtc, visit.Window.CleanupEndUtc, visit.EmployeeIds);

            var allocation = PlaceAllocator.Evaluate(cluster, candidate, null, options.MaxUnassignedCluster);
            if (allocation != AllocationOutcome.Allowed)
                return OperationResult<AppointmentView>.Failure(MapAllocationError(allocation));

            var now = clock.GetUtcNow();
            var durationMinutes = (int)(visit.Window.ServiceEndUtc - visit.Window.StartUtc).TotalMinutes;
            var cleanupMinutes = (int)(visit.Window.CleanupEndUtc - visit.Window.ServiceEndUtc).TotalMinutes;

            var insert = new AppointmentInsert(
                command.OrganizationId,
                command.BranchId,
                appointmentId,
                command.CustomerId,
                command.EmployeeId,
                initialStatus,
                visit.Window.StartUtc,
                visit.Window.ServiceEndUtc,
                visit.Window.CleanupEndUtc,
                durationMinutes,
                cleanupMinutes,
                notes,
                command.RequestId,
                command.ActorMemberId,
                now,
                command.ServiceIds,
                command.BookingSourceId);

            var history = new AppointmentHistoryInsert(
                command.OrganizationId,
                command.BranchId,
                Guid.NewGuid(),
                appointmentId,
                AppointmentEventType.Created,
                command.ActorMemberId,
                now,
                null,
                null,
                initialStatus,
                null,
                command.EmployeeId,
                null,
                visit.Window.StartUtc);

            return await tx.InsertAsync(insert, history, ct);
        }, ct);
    }

    private async Task<OperationResult<AppointmentView>> ChangeAsync<T>(
        Guid accountId, Guid actorMemberId, T input,
        Func<IAppointmentTransaction, AppointmentRecord, Task<OperationResult<AppointmentView>>> change,
        CancellationToken ct) where T : IScheduleChange
    {
        return await store.ExecuteBranchLockedAsync(input.OrganizationId, input.BranchId, async tx =>
        {
            var existing = await tx.GetForUpdateAsync(input.OrganizationId, input.BranchId, input.AppointmentId, ct);
            if (existing is null)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.NotFound);
            WorkRequest? workRequest = null;
            if (existing.WorkRevision.HasValue)
            {
                if (pendingWork is null) return OperationResult<AppointmentView>.Failure(WorkErrors.Conflict);
                var check = await pendingWork.PrepareAsync(accountId, actorMemberId, existing, input, ct);
                if (!check.IsSuccess) return OperationResult<AppointmentView>.Failure(check.Error!);
                workRequest = check.Value;
                if (workRequest is null)
                    return await pendingWork.ReplayAsync(existing, ct);
            }
            if (existing.Version != input.ExpectedVersion)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);
            var result = await change(tx, existing);
            if (result.IsSuccess && workRequest is not null)
                await pendingWork!.CopyAsync(result.Value!, actorMemberId, existing.WorkRevision!.Value, workRequest, ct);
            return result;
        }, ct);
    }

    public async Task<OperationResult<AppointmentView>> MoveAsync(
        Guid actorMemberId,
        MoveAppointmentInput input,
        CancellationToken ct,
        Guid accountId = default)
    {
        if (input.ExpectedVersion <= 0)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);

        return await ChangeAsync(accountId, actorMemberId, input, async (tx, existing) =>
        {
            if (!AppointmentTransitions.CanMove(existing.Status))
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.InvalidStatus);

            var serviceIds = input.ServiceIds ?? existing.ServiceIds;
            var resolved = await ResolveCandidateAsync(
                input.OrganizationId,
                input.BranchId,
                input.LocalStart,
                input.LocalEnd,
                serviceIds,
                existing.EmployeeId,
                null,
                ct);
            if (!resolved.IsSuccess)
                return OperationResult<AppointmentView>.Failure(resolved.Error!);

            var (visit, zone) = resolved.Value!;
            if (existing.EmployeeId is { } named && !visit.EmployeeIds.Contains(named))
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.EmployeeUnavailable);

            var clusterItems = await tx.LoadOverlapClusterAsync(
                input.OrganizationId,
                input.BranchId,
                visit.Window.StartUtc,
                visit.Window.CleanupEndUtc,
                ct);

            var cluster = await BuildReservedSlotsAsync(input.OrganizationId, input.BranchId, clusterItems, zone, ct);
            var candidate = new ReservedSlot(existing.Id, existing.EmployeeId, visit.Window.StartUtc, visit.Window.CleanupEndUtc, visit.EmployeeIds);

            var allocation = PlaceAllocator.Evaluate(cluster, candidate, existing.Id, options.MaxUnassignedCluster);
            if (allocation != AllocationOutcome.Allowed)
                return OperationResult<AppointmentView>.Failure(MapAllocationError(allocation));

            var now = clock.GetUtcNow();
            var durationMinutes = (int)(visit.Window.ServiceEndUtc - visit.Window.StartUtc).TotalMinutes;
            var cleanupMinutes = (int)(visit.Window.CleanupEndUtc - visit.Window.ServiceEndUtc).TotalMinutes;

            var update = new AppointmentUpdate(
                existing.OrganizationId,
                existing.BranchId,
                existing.Id,
                input.ExpectedVersion,
                existing.EmployeeId,
                existing.Status,
                visit.Window.StartUtc,
                visit.Window.ServiceEndUtc,
                visit.Window.CleanupEndUtc,
                durationMinutes,
                cleanupMinutes,
                now,
                input.ServiceIds);

            var history = new AppointmentHistoryInsert(
                existing.OrganizationId,
                existing.BranchId,
                Guid.NewGuid(),
                existing.Id,
                AppointmentEventType.Rescheduled,
                actorMemberId,
                now,
                null,
                existing.Status,
                existing.Status,
                existing.EmployeeId,
                existing.EmployeeId,
                existing.StartAt,
                visit.Window.StartUtc);

            return await tx.UpdateAsync(update, history, ct);
        }, ct);
    }

    public async Task<OperationResult<AppointmentView>> AssignAsync(
        Guid actorMemberId,
        AssignAppointmentInput input,
        CancellationToken ct,
        Guid accountId = default)
    {
        if (input.ExpectedVersion <= 0)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);
        if (input.EmployeeId == Guid.Empty)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.EmployeeUnavailable);

        return await ChangeAsync(accountId, actorMemberId, input, async (tx, existing) =>
        {
            var nextStatus = AppointmentTransitions.ForAssign(existing.Status, input.Confirm);
            if (nextStatus is null)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.InvalidStatus);

            var zone = await store.GetBranchTimeZoneAsync(input.OrganizationId, input.BranchId, ct);
            if (zone is null)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.NotFound);

            var localStart = DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(existing.StartAt, zone).DateTime, DateTimeKind.Unspecified);
            var visitResult = await visits.CheckAsync(
                new VisitInput(input.OrganizationId, input.BranchId, localStart, existing.ServiceIds, input.EmployeeId),
                existing.DurationMinutes,
                ct);
            if (!visitResult.IsSuccess)
                return OperationResult<AppointmentView>.Failure(visitResult.Error!);

            if (!visitResult.Value!.EmployeeIds.Contains(input.EmployeeId))
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.EmployeeUnavailable);

            var clusterItems = await tx.LoadOverlapClusterAsync(
                input.OrganizationId,
                input.BranchId,
                existing.StartAt,
                existing.CleanupEndAt,
                ct);

            var cluster = await BuildReservedSlotsAsync(input.OrganizationId, input.BranchId, clusterItems, zone, ct);
            var candidate = new ReservedSlot(existing.Id, input.EmployeeId, existing.StartAt, existing.CleanupEndAt, [input.EmployeeId]);

            var allocation = PlaceAllocator.Evaluate(cluster, candidate, existing.Id, options.MaxUnassignedCluster);
            if (allocation != AllocationOutcome.Allowed)
                return OperationResult<AppointmentView>.Failure(MapAllocationError(allocation));

            var now = clock.GetUtcNow();
            var update = new AppointmentUpdate(
                existing.OrganizationId,
                existing.BranchId,
                existing.Id,
                input.ExpectedVersion,
                input.EmployeeId,
                nextStatus,
                existing.StartAt,
                existing.ServiceEndAt,
                existing.CleanupEndAt,
                existing.DurationMinutes,
                existing.CleanupMinutes,
                now,
                null);

            var history = new AppointmentHistoryInsert(
                existing.OrganizationId,
                existing.BranchId,
                Guid.NewGuid(),
                existing.Id,
                AppointmentEventType.Assigned,
                actorMemberId,
                now,
                null,
                existing.Status,
                nextStatus,
                existing.EmployeeId,
                input.EmployeeId,
                existing.StartAt,
                existing.StartAt);

            return await tx.UpdateAsync(update, history, ct);
        }, ct);
    }

    public async Task<OperationResult<AppointmentView>> ConfirmAsync(
        Guid actorMemberId,
        ConfirmAppointmentInput input,
        CancellationToken ct)
    {
        if (input.ExpectedVersion <= 0)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);

        return await store.ExecuteBranchLockedAsync(input.OrganizationId, input.BranchId, async tx =>
        {
            var existing = await tx.GetForUpdateAsync(input.OrganizationId, input.BranchId, input.AppointmentId, ct);
            if (existing is null)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.NotFound);
            if (existing.Version != input.ExpectedVersion)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);
            if (!AppointmentTransitions.CanConfirm(existing.Status))
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.InvalidStatus);

            var now = clock.GetUtcNow();
            var update = new AppointmentUpdate(
                existing.OrganizationId,
                existing.BranchId,
                existing.Id,
                input.ExpectedVersion,
                existing.EmployeeId,
                AppointmentStatus.Confirmed,
                existing.StartAt,
                existing.ServiceEndAt,
                existing.CleanupEndAt,
                existing.DurationMinutes,
                existing.CleanupMinutes,
                now,
                null);

            var history = new AppointmentHistoryInsert(
                existing.OrganizationId,
                existing.BranchId,
                Guid.NewGuid(),
                existing.Id,
                AppointmentEventType.Confirmed,
                actorMemberId,
                now,
                null,
                existing.Status,
                AppointmentStatus.Confirmed,
                existing.EmployeeId,
                existing.EmployeeId,
                existing.StartAt,
                existing.StartAt);

            return await tx.UpdateAsync(update, history, ct);
        }, ct);
    }

    public async Task<OperationResult<AppointmentView>> CancelAsync(
        Guid actorMemberId,
        CancelAppointmentInput input,
        CancellationToken ct)
    {
        if (input.ExpectedVersion <= 0)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);

        var reason = NormalizeOptional(input.Reason);
        if (reason is not null && reason.Length > options.MaxReasonLength)
            return OperationResult<AppointmentView>.Failure(AppointmentErrors.Validation("reason", "Reason exceeds maximum length."));

        return await store.ExecuteBranchLockedAsync(input.OrganizationId, input.BranchId, async tx =>
        {
            var existing = await tx.GetForUpdateAsync(input.OrganizationId, input.BranchId, input.AppointmentId, ct);
            if (existing is null)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.NotFound);
            if (existing.Version != input.ExpectedVersion)
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.StaleVersion);
            if (existing.WorkRevision.HasValue)
                return OperationResult<AppointmentView>.Failure(WorkErrors.Cancellation);
            if (!AppointmentTransitions.CanCancel(existing.Status))
                return OperationResult<AppointmentView>.Failure(AppointmentErrors.InvalidStatus);

            var now = clock.GetUtcNow();
            var update = new AppointmentUpdate(
                existing.OrganizationId,
                existing.BranchId,
                existing.Id,
                input.ExpectedVersion,
                existing.EmployeeId,
                AppointmentStatus.Cancelled,
                existing.StartAt,
                existing.ServiceEndAt,
                existing.CleanupEndAt,
                existing.DurationMinutes,
                existing.CleanupMinutes,
                now,
                null);

            var history = new AppointmentHistoryInsert(
                existing.OrganizationId,
                existing.BranchId,
                Guid.NewGuid(),
                existing.Id,
                AppointmentEventType.Cancelled,
                actorMemberId,
                now,
                reason,
                existing.Status,
                AppointmentStatus.Cancelled,
                existing.EmployeeId,
                existing.EmployeeId,
                existing.StartAt,
                existing.StartAt);

            return await tx.UpdateAsync(update, history, ct);
        }, ct);
    }

    private async Task<OperationResult<(VisitResult Visit, TimeZoneInfo Zone)>> ResolveCandidateAsync(
        Guid organizationId,
        Guid branchId,
        DateTime localStart,
        DateTime? localEnd,
        Guid[] serviceIds,
        Guid? employeeId,
        int? overrideDurationMinutes,
        CancellationToken ct)
    {
        var inspected = await ResolveCandidateInspectionAsync(
            organizationId, branchId, localStart, localEnd, serviceIds, employeeId, overrideDurationMinutes, ct);
        return inspected.Map(v => (new VisitResult(v.Visit.EmployeeIds, v.Visit.Window), v.Zone));
    }

    private async Task<OperationResult<(VisitInspection Visit, TimeZoneInfo Zone)>> ResolveCandidateInspectionAsync(
        Guid organizationId,
        Guid branchId,
        DateTime localStart,
        DateTime? localEnd,
        Guid[] serviceIds,
        Guid? employeeId,
        int? overrideDurationMinutes,
        CancellationToken ct)
    {
        var zone = await store.GetBranchTimeZoneAsync(organizationId, branchId, ct);
        if (zone is null)
            return OperationResult<(VisitInspection, TimeZoneInfo)>.Failure(AppointmentErrors.NotFound);

        int? explicitMinutes = overrideDurationMinutes;
        if (explicitMinutes is null)
        {
            var duration = AppointmentTime.ResolveDurationMinutes(localStart, localEnd, zone);
            if (!duration.IsValid)
            {
                return OperationResult<(VisitInspection, TimeZoneInfo)>.Failure(
                    duration.Error == AppointmentTimeError.InvalidEnd
                        ? AppointmentErrors.InvalidEnd
                        : new ApplicationError("invalid_local_time", "Check the visit details.", ErrorKind.Validation));
            }

            explicitMinutes = duration.Minutes;
        }

        var visit = await visits.InspectAsync(
            new VisitInput(organizationId, branchId, localStart, serviceIds, employeeId),
            explicitMinutes,
            ct);
        if (!visit.IsSuccess)
            return OperationResult<(VisitInspection, TimeZoneInfo)>.Failure(visit.Error!);

        return OperationResult<(VisitInspection, TimeZoneInfo)>.Success((visit.Value!, zone));
    }

    private async Task<IReadOnlyList<ReservedSlot>> BuildReservedSlotsAsync(
        Guid organizationId,
        Guid branchId,
        IReadOnlyList<AppointmentClusterItem> items,
        TimeZoneInfo zone,
        CancellationToken ct)
    {
        var result = new List<ReservedSlot>(items.Count);
        foreach (var item in items)
        {
            if (item.EmployeeId is { } named)
            {
                result.Add(new ReservedSlot(item.AppointmentId, named, item.StartUtc, item.CleanupEndUtc, [named]));
                continue;
            }

            var localStart = DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(item.StartUtc, zone).DateTime, DateTimeKind.Unspecified);
            var eligibility = await visits.CheckAsync(
                new VisitInput(organizationId, branchId, localStart, item.ServiceIds, null),
                item.DurationMinutes,
                ct);

            var eligible = eligibility.IsSuccess ? eligibility.Value!.EmployeeIds : [];
            result.Add(new ReservedSlot(item.AppointmentId, null, item.StartUtc, item.CleanupEndUtc, eligible));
        }

        return result;
    }

    private static ApplicationError MapAllocationError(AllocationOutcome outcome) => outcome switch
    {
        AllocationOutcome.SlotUnavailable => AppointmentErrors.SlotUnavailable,
        AllocationOutcome.NoPlaceAvailable => AppointmentErrors.NoPlaceAvailable,
        AllocationOutcome.ClusterTooLarge => AppointmentErrors.CapacityCheckTooLarge,
        _ => AppointmentErrors.NoPlaceAvailable
    };

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
