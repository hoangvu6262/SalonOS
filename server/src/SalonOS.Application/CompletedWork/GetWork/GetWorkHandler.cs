using SalonOS.Application.Abstractions.CompletedWork;
using SalonOS.Application.Appointments;
using SalonOS.Application.Common;

namespace SalonOS.Application.CompletedWork.GetWork;

public sealed class GetWorkHandler(WorkAccess access, IWorkStore store)
{
    public async Task<OperationResult<WorkResult>> HandleAsync(Guid accountId, WorkKey key, bool history, CancellationToken ct)
    {
        var check = await access.CheckAsync(accountId, key, history, ct);
        if (!check.IsSuccess) return OperationResult<WorkResult>.Failure(check.Error!);
        var grant = check.Value!;
        var rows = await store.ReadAsync(key, grant.CanManage ? null : grant.MemberId, history, ct);
        return rows is null
            ? OperationResult<WorkResult>.Failure(AppointmentErrors.NotFound)
            : OperationResult<WorkResult>.Success(new(grant.CanManage, rows));
    }
}
