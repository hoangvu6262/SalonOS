using SalonOS.Domain.Gmail;
namespace SalonOS.Application.Gmail;

public sealed record Inbox(Guid Id, Guid? BranchId, string Email, string Status, DateOnly StartDate,
    long Version, DateTimeOffset? LastSuccess, string? Failure, bool Busy);
public sealed record RunSummary(Guid Id, bool Manual, string Status, DateTimeOffset QueuedAt, DateTimeOffset? FinishedAt,
    int Scanned, int Parsed, int Ignored, int Review, int Failed, string? Failure);
public sealed record Challenge(Guid AccountId, string SessionHash, InboxScope Scope, Guid Id, long Version,
    Guid Nonce, DateTimeOffset ExpiresAt, string Verifier);
public sealed record Grant(string Email, string RefreshToken, DateTimeOffset? ExpiresAt);
public sealed record TransitionResult(bool Applied, string? RefreshToken = null);
public sealed record SyncSettings(int ReconcileSeconds = 21600, string? Topic = null)
{
    public static readonly TimeSpan ConsentLifetime = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan LeaseDuration = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan RetryDelay = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan QueueCheck = TimeSpan.FromSeconds(5);
}

public interface IGmailStore
{
    Task<IReadOnlyList<Inbox>> ListAsync(InboxScope scope, CancellationToken ct);
    Task<IReadOnlyList<RunSummary>?> HistoryAsync(InboxScope scope, Guid id, CancellationToken ct);
    Task<bool> BeginAsync(Challenge request, DateOnly? start, CancellationToken ct);
    Task<bool> ConsumeAsync(Challenge request, CancellationToken ct);
    Task<bool> ConnectAsync(Challenge request, Grant grant, CancellationToken ct);
    Task<TransitionResult> ChangeAsync(InboxScope scope, Guid id, long version, ConnectionAction action, CancellationToken ct);
    Task<Guid?> QueueAsync(InboxScope scope, Guid id, long version, CancellationToken ct);
}

public interface IGoogleAuthorization
{
    bool Configured { get; }
    string Url(Challenge challenge);
    Challenge? Read(string state);
    Task<Grant> ExchangeAsync(string code, string verifier, CancellationToken ct);
    Task<bool> RevokeAsync(string token, CancellationToken ct);
}

public sealed class GoogleFailure(string reason, TimeSpan? retryAfter = null) : Exception(reason)
{
    public const string Revoked = "revoked";
    public const string Temporary = "temporary";
    public const string Missing = "missing";
    public const string RevokeFailed = "revoke_failed";
    public TimeSpan? RetryAfter => retryAfter;
}

public interface IGmailHistoryQueue
{
    Task SignalAsync(string email, decimal historyId, CancellationToken ct);
}
