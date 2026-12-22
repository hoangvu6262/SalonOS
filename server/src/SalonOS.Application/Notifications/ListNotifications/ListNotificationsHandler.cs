using SalonOS.Application.Common;

namespace SalonOS.Application.Notifications.ListNotifications;

public sealed class ListNotificationsHandler(NotificationAccess access, INotificationStore store)
{
    public async Task<OperationResult<NotificationPage>> HandleAsync(Guid account, Guid organization, Guid? branch, CancellationToken ct)
    {
        var result = await access.EvaluateAsync(account, organization, branch, ct);
        if (result.Error is { } error) return OperationResult<NotificationPage>.Failure(error);
        var shared = branch == null || (await access.EvaluateAsync(account, organization, null, ct)).IsSuccess;
        return OperationResult<NotificationPage>.Success(await store.ListAsync(account, organization, branch, shared, ct));
    }
}
