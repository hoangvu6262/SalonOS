using SalonOS.Application.Gmail;

namespace SalonOS.Application.Notifications;

public interface INotificationChangeFeed
{
    Task ListenAsync(Func<Guid, Task> changed, Func<InboxScope, Task> gmailChanged, Func<Task> reconnected, CancellationToken ct);
}
