using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SalonOS.Application.Gmail;

namespace SalonOS.Api.Notifications;

[Authorize]
public sealed class NotificationHub(GmailAccess gmailAccess) : Hub
{
    public const string Path = "/hubs/notifications";
    public const string Changed = "NotificationsChanged";
    public const string GmailChanged = "GmailConnectionsChanged";

    public static string GmailGroup(InboxScope scope) =>
        $"gmail/{scope.OrganizationId}/{scope.BranchId}";

    public async Task SubscribeGmail(Guid organizationId, Guid? branchId)
    {
        var scope = new InboxScope(organizationId, branchId);
        if (!Guid.TryParse(Context.UserIdentifier, out var account) ||
            (await gmailAccess.CheckAsync(account, scope, Context.ConnectionAborted) is not null &&
             !(await gmailAccess.RoutingAsync(account, scope, Context.ConnectionAborted)).IsSuccess &&
             !(await gmailAccess.BookingsAsync(account, scope, Context.ConnectionAborted)).IsSuccess))
            throw new HubException("Gmail subscription denied.");

        await Groups.AddToGroupAsync(Context.ConnectionId, GmailGroup(scope), Context.ConnectionAborted);
    }
}
