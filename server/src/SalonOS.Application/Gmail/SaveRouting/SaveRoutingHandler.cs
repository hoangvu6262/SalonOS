using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Gmail.SaveRouting;

public sealed class SaveRoutingHandler(GmailAccess access, IGmailRoutingStore store)
{
    public async Task<OperationResult<long>> HandleAsync(Guid account, InboxScope scope, Guid id,
        RoutingEdit edit, CancellationToken ct)
    {
        var allowed = await access.RoutingAsync(account, scope, ct);
        if (!allowed.IsSuccess) return OperationResult<long>.Failure(allowed.Error!);
        if (!allowed.Value!.Sources || (!allowed.Value.Services && edit.Sources.Any(s => s.Services != null)) ||
            (!allowed.Value.Employees && edit.Sources.Any(s => s.Staff.Length > 0)))
            return OperationResult<long>.Failure(AuthorizationErrors.PermissionDenied);
        if (edit.Version < 1 || edit.Sources.Select(s => s.Provider).Distinct().Count() != edit.Sources.Length ||
            edit.Sources.Any(s => s.CustomerSourceId == Guid.Empty ||
                s.Branches.Any(b => b.BranchId == Guid.Empty ||
                    (string.IsNullOrWhiteSpace(b.StoreId) && string.IsNullOrWhiteSpace(b.SalonName)
                     && string.IsNullOrWhiteSpace(b.Address))) ||
                s.Staff.Any(a => a.EmployeeId == Guid.Empty || string.IsNullOrWhiteSpace(a.Alias))))
            return OperationResult<long>.Failure(GmailErrors.Invalid);
        return await store.ReplaceAsync(allowed.Value!, id, edit, ct);
    }
}
