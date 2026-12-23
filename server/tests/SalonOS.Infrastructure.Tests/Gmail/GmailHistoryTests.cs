using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SalonOS.Application.Gmail;
using SalonOS.Application.Gmail.ProcessInbox;
using SalonOS.Application.Notifications;
using SalonOS.Application.Notifications.ListNotifications;
using SalonOS.Application.Notifications.MarkRead;
using SalonOS.Domain.Gmail;
using SalonOS.Infrastructure.Persistence;
using SalonOS.Infrastructure.Persistence.Entities.Gmail;
using SalonOS.Infrastructure.Tests.Authorization;
using Xunit;

namespace SalonOS.Infrastructure.Tests.Gmail;

[Collection("Gmail queue")]
public sealed class GmailHistoryTests
{
    [PostgresFact]
    public async Task SignalDuringRunIsDurableAndRepeatedHistoryIsIgnored()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var history = scope.ServiceProvider.GetRequiredService<IGmailHistoryQueue>();
        var id = Guid.NewGuid();
        const string email = "push@example.org";
        db.GmailConnections.Add(new GmailConnection
        {
            OrganizationId = s.OrganizationId, Id = id, Email = email, Status = ConnectionState.Active,
            StartDate = new DateOnly(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow.AddHours(6), Checkpoint = "100"
        });
        GmailTestSource.Add(db, s, id);
        await GmailTestSource.AddComboAsync(db, s, id);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        await history.SignalAsync(email, 101, default);
        var first = await queue.ClaimAsync(default);
        Assert.NotNull(first);
        await history.SignalAsync(email, 102, default);
        await queue.FinishAsync(first, "101", null, default);
        db.ChangeTracker.Clear();
        var second = await queue.ClaimAsync(default);
        Assert.NotNull(second);
        await queue.FinishAsync(second, "102", null, default);
        db.ChangeTracker.Clear();
        await history.SignalAsync(email, 102, default);
        await history.SignalAsync(email, 101, default);
        Assert.Null(await queue.ClaimAsync(default));
        var row = await db.GmailConnections.AsNoTracking().SingleAsync(c => c.Id == id);
        Assert.Null(row.PushHistoryId);
        Assert.Equal("102", row.Checkpoint);
        await history.SignalAsync(email, 103, default);
        var failed = await queue.ClaimAsync(default);
        Assert.NotNull(failed);
        await queue.FinishAsync(failed, null, new GoogleFailure(GoogleFailure.Temporary), default);
        await history.SignalAsync(email, 104, default);
        Assert.Null(await queue.ClaimAsync(default));
    }

    [PostgresFact]
    public async Task CandidateReadStateIsPerAccountAndBranchScoped()
    {
        await using var s = await AuthorizationScenario.CreateAsync();
        await using var scope = s.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SalonOSDbContext>();
        var queue = scope.ServiceProvider.GetRequiredService<ISyncQueue>();
        var list = scope.ServiceProvider.GetRequiredService<ListNotificationsHandler>();
        var read = scope.ServiceProvider.GetRequiredService<MarkReadHandler>();
        var id = Guid.NewGuid();
        db.GmailConnections.Add(new GmailConnection
        {
            OrganizationId = s.OrganizationId, Id = id, BranchId = s.BranchAId,
            Email = "candidate@example.org", Status = ConnectionState.Active,
            StartDate = new DateOnly(2026, 1, 1), NextPoll = DateTimeOffset.UtcNow
        });
        GmailTestSource.Add(db, s, id);
        await GmailTestSource.AddComboAsync(db, s, id);
        await db.SaveChangesAsync();
        var job = await queue.ClaimAsync(default);
        Assert.NotNull(job);
        var feed = scope.ServiceProvider.GetRequiredService<INotificationChangeFeed>();
        using var listenerCancellation = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var gmailChanged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var listener = feed.ListenAsync(account =>
        {
            if (account == s.MemberAccountId) changed.TrySetResult();
            return Task.CompletedTask;
        }, actualScope =>
        {
            if (actualScope == new InboxScope(s.OrganizationId, s.BranchAId)) gmailChanged.TrySetResult();
            return Task.CompletedTask;
        }, () => { connected.TrySetResult(); return Task.CompletedTask; }, listenerCancellation.Token);
        try
        {
            await connected.Task.WaitAsync(listenerCancellation.Token);
            await queue.RecordAsync(job, "candidate", new(MessageState.Parsed, "TEST",
                new DateTime(2027, 1, 1, 13, 0, 0), Service: "Test", NoPreference: true), default);
            await changed.Task.WaitAsync(listenerCancellation.Token);
            await queue.FinishAsync(job, "100", null, default);
            await gmailChanged.Task.WaitAsync(listenerCancellation.Token);
        }
        finally
        {
            await listenerCancellation.CancelAsync();
            try { await listener; }
            catch (OperationCanceledException) { }
        }
        var admin = await list.HandleAsync(s.AdminAccountId, s.OrganizationId, s.BranchAId, default);
        var member = await list.HandleAsync(s.MemberAccountId, s.OrganizationId, s.BranchAId, default);
        Assert.Equal(1, admin.Value!.UnreadCount);
        var notification = Assert.Single(member.Value!.Items);
        Assert.Equal(1, member.Value.UnreadCount);
        Assert.True((await read.HandleAsync(s.AdminAccountId, s.OrganizationId, s.BranchAId, notification.Id, default)).IsSuccess);
        Assert.Equal(0, (await list.HandleAsync(s.AdminAccountId, s.OrganizationId, s.BranchAId, default)).Value!.UnreadCount);
        Assert.Equal(1, (await list.HandleAsync(s.MemberAccountId, s.OrganizationId, s.BranchAId, default)).Value!.UnreadCount);
        Assert.False((await read.HandleAsync(s.MemberAccountId, s.OrganizationId, s.BranchBId, notification.Id, default)).IsSuccess);
        var root = $"/api/v1/organizations/{s.OrganizationId}/notifications";
        Assert.Equal(HttpStatusCode.NotFound, (await s.MemberClient.PostAsJsonAsync(
            root + $"/{notification.Id}/read?branchId={s.BranchBId}", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await s.MemberClient.GetAsync(root)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.MemberClient.GetAsync(
            $"/api/v1/organizations/{Guid.NewGuid()}/notifications")).StatusCode);
        Assert.True((await read.HandleAsync(s.MemberAccountId, s.OrganizationId, s.BranchAId, null, default)).IsSuccess);
        Assert.Equal(0, (await list.HandleAsync(s.MemberAccountId, s.OrganizationId, s.BranchAId, default)).Value!.UnreadCount);
    }
}
