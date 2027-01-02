using SalonOS.Application.Abstractions.Appointments;
using SalonOS.Application.Common;
using SalonOS.Application.CompletedWork;

namespace SalonOS.Application.Abstractions.CompletedWork;

public interface IWorkStore
{
    Task<IReadOnlyList<WorkRevision>?> ReadAsync(WorkKey key, Guid? ownMemberId, bool history, CancellationToken ct);
    Task<bool> IsAssignedAsync(WorkKey key, Guid memberId, CancellationToken ct);
    Task<SavedRequest?> FindRequestAsync(WorkKey key, Guid requestId, CancellationToken ct);
    Task<OperationResult<WorkReceipt>> AppendAsync(WorkKey key, Guid actor, WorkInput input, WorkRequest request, CancellationToken ct);
    Task CopyAsync(AppointmentView visit, Guid actor, long previousRevision, WorkRequest request, CancellationToken ct);
}
