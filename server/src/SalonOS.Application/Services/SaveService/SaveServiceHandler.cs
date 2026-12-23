using SalonOS.Domain.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Services.SaveService;

public sealed class SaveServiceHandler(ServiceAccess access, IServiceStore store)
{
    public async Task<OperationResult<ServiceRow>> HandleAsync(Guid account, Guid org, Guid? id, ServiceEdit edit, CancellationToken ct)
    {
        var grant = await access.CheckAsync(account, org, null, PermissionCodes.ServicesManage, ct);
        if (!grant.IsSuccess) return OperationResult<ServiceRow>.Failure(grant.Error!);
        var field = string.IsNullOrWhiteSpace(edit.Code) ? nameof(edit.Code)
            : string.IsNullOrWhiteSpace(edit.Name) ? nameof(edit.Name)
            : edit.DefaultMinutes is <= 0 ? nameof(edit.DefaultMinutes)
            : (id.HasValue ? edit.ExpectedVersion <= 0 : edit.ExpectedVersion != 0) ? nameof(edit.ExpectedVersion) : null;
        if (field != null) return OperationResult<ServiceRow>.Failure(ServiceErrors.Invalid(field));
        return await store.SaveAsync(org, id, edit with { Code = edit.Code.Trim(), Name = edit.Name.Trim() }, ct);
    }
}
