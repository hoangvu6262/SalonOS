using SalonOS.Application.Authorization;
using SalonOS.Application.Common;

namespace SalonOS.Application.Notifications.MarkRead;

public sealed class MarkReadHandler(NotificationAccess access, INotificationStore store)
{
    public async Task<OperationResult<bool>> HandleAsync(Guid account, Guid organization, Guid? branch, Guid? id, CancellationToken ct)
    {
        var result = await access.EvaluateAsync(account, organization, branch, ct);
        if (result.Error is { } error) return OperationResult<bool>.Failure(error);
        var shared = branch == null || (await access.EvaluateAsync(account, organization, null, ct)).IsSuccess;
        return await store.ReadAsync(account, organization, branch, shared, id, ct)
            ? OperationResult<bool>.Success(true)
            : OperationResult<bool>.Failure(AuthorizationErrors.ResourceNotFound);
    }
}
