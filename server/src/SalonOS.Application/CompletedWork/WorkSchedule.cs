using System.Text.Json;
using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Abstractions.CompletedWork;
using SalonOS.Application.Appointments;
using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.CompletedWork;

public sealed class WorkSchedule(WorkAccess access, IWorkStore store, IAppointmentStore appointments)
{
    // Called under the scheduler's branch and appointment locks. A null request means a verified replay.
    public async Task<OperationResult<WorkRequest?>> PrepareAsync<T>(Guid account, Guid actor, AppointmentRecord visit,
        T input, CancellationToken ct) where T : IScheduleChange
    {
        var key = new WorkKey(visit.OrganizationId, visit.BranchId, visit.Id);
        var check = await access.CheckAsync(account, key, true, ct);
        if (!check.IsSuccess) return OperationResult<WorkRequest?>.Failure(check.Error!);
        if (check.Value!.MemberId != actor)
            return OperationResult<WorkRequest?>.Failure(AuthorizationErrors.PermissionDenied);
        if (input.RequestId is not Guid id || id == Guid.Empty)
            return OperationResult<WorkRequest?>.Failure(WorkErrors.Conflict);

        var identity = JsonSerializer.Serialize(new { actor, operation = typeof(T).Name, input });
        var replay = await store.FindRequestAsync(key, id, ct);
        if (replay is not null)
            return replay.Identity == identity
                ? OperationResult<WorkRequest?>.Success(null)
                : OperationResult<WorkRequest?>.Failure(WorkErrors.Conflict);

        return input.ExpectedRevision == visit.WorkRevision
            ? OperationResult<WorkRequest?>.Success(new(id, identity))
            : OperationResult<WorkRequest?>.Failure(WorkErrors.Conflict);
    }

    public async Task<OperationResult<AppointmentView>> ReplayAsync(AppointmentRecord visit, CancellationToken ct)
    {
        var current = await appointments.GetByIdAsync(visit.OrganizationId, visit.BranchId, visit.Id, null, ct);
        return current is null
            ? OperationResult<AppointmentView>.Failure(AppointmentErrors.NotFound)
            : OperationResult<AppointmentView>.Success(current);
    }

    public Task CopyAsync(AppointmentView visit, Guid actor, long previousRevision, WorkRequest request, CancellationToken ct) =>
        store.CopyAsync(visit, actor, previousRevision, request, ct);
}
