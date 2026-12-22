using SalonOS.Application.Authorization;
using SalonOS.Application.Common;
using SalonOS.Domain.Authorization;

namespace SalonOS.Application.Notifications;

public static class NotificationEvents
{
    public const string BookingCandidate = "booking_candidate";
    public const string BookingReview = "booking_review";
}

public sealed record NotificationItem(Guid Id, string EventType, DateTimeOffset CreatedAt, DateTimeOffset? ReadAt);
public sealed record NotificationPage(int UnreadCount, IReadOnlyList<NotificationItem> Items);

public interface INotificationStore
{
    Task<NotificationPage> ListAsync(Guid account, Guid organization, Guid? branch, bool includeShared, CancellationToken ct);
    Task<bool> ReadAsync(Guid account, Guid organization, Guid? branch, bool includeShared, Guid? id, CancellationToken ct);
    Task PublishCandidateAsync(Guid organization, Guid? branch, Guid connection, string message, string eventType, CancellationToken ct);
}

public sealed class NotificationAccess(IAccessEvaluator evaluator)
{
    public Task<OperationResult<AccessSnapshot>> EvaluateAsync(Guid account, Guid organization, Guid? branch, CancellationToken ct) =>
        evaluator.EvaluateAsync(new(account, organization, branch, FeatureCodes.Notifications,
            PermissionCodes.NotificationsRead, ResourceScopeRequirement.Assignment), ct);
}
