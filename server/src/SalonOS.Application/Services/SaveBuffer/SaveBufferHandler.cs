using SalonOS.Domain.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Services.SaveBuffer;

public sealed class SaveBufferHandler(ServiceAccess access, IServiceStore store)
{
    public async Task<OperationResult<long>> HandleAsync(Guid account, Guid org, Guid? branch, BufferEdit edit, CancellationToken ct)
    {
        var grant = await access.CheckAsync(account, org, branch,
            branch.HasValue ? PermissionCodes.ServicesManageBranch : PermissionCodes.ServicesManage, ct);
        if (!grant.IsSuccess) return OperationResult<long>.Failure(grant.Error!);
        if (edit.BufferMinutes is < 0 || (!branch.HasValue && edit.BufferMinutes == null) || edit.ExpectedVersion < 0)
            return OperationResult<long>.Failure(ServiceErrors.Invalid(nameof(edit.BufferMinutes)));
        return await store.BufferAsync(org, branch, edit, ct);
    }
}
