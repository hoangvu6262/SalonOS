using SalonOS.Application.Authorization;
using SalonOS.Domain.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Services.SaveOffering;

public sealed class SaveOfferingHandler(ServiceAccess access, IServiceStore store)
{
    public async Task<OperationResult<long>> HandleAsync(Guid account, Guid org, Guid branch, Guid id, OfferingEdit edit, CancellationToken ct)
    {
        var grant = await access.CheckAsync(account, org, branch, PermissionCodes.ServicesManageBranch, ct);
        if (!grant.IsSuccess) return OperationResult<long>.Failure(grant.Error!);
        if (edit.EmployeeIds != null && !ServiceAccess.Directory(grant.Value!))
            return OperationResult<long>.Failure(AuthorizationErrors.PermissionDenied);
        var field = edit.DurationMinutes is <= 0 ? nameof(edit.DurationMinutes)
            : edit.BufferMinutes is < 0 ? nameof(edit.BufferMinutes)
            : edit.ExpectedVersion < 0 ? nameof(edit.ExpectedVersion)
            : edit.EmployeeIds is { } ids && (ids.Contains(Guid.Empty) || ids.Distinct().Count() != ids.Length)
                ? nameof(edit.EmployeeIds) : null;
        if (field != null) return OperationResult<long>.Failure(ServiceErrors.Invalid(field));
        return await store.OfferAsync(org, branch, id, edit, ct);
    }
}
