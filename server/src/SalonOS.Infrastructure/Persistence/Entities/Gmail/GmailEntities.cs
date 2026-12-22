using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using SalonOS.Domain.Gmail;

namespace SalonOS.Infrastructure.Persistence.Entities.Gmail;

[Table("gmail_connections", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(Id))]
public sealed class GmailConnection
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("id")] public Guid Id { get; set; }
    [Column("branch_id")] public Guid? BranchId { get; set; }
    [Column("email")] public string? Email { get; set; }
    [Column("start_date")] public DateOnly StartDate { get; set; }
    [Column("status")] public ConnectionState Status { get; set; }
    [Column("version")] public long Version { get; set; } = 1;
    [Column("nonce")] public Guid? Nonce { get; set; }
    [Column("expires_at")] public DateTimeOffset? ExpiresAt { get; set; }
    [Column("checkpoint")] public string? Checkpoint { get; set; }
    [Column("last_success")] public DateTimeOffset? LastSuccess { get; set; }
    [Column("failure")] public string? Failure { get; set; }
    [Column("attempts")] public int Attempts { get; set; }
    [Column("watch_expires_at")] public DateTimeOffset? WatchExpiresAt { get; set; }
    [Column("push_history_id")] public decimal? PushHistoryId { get; set; }
    [Column("next_poll")] public DateTimeOffset NextPoll { get; set; }
}

[Table("gmail_credentials", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(ConnectionId))]
public sealed class GmailCredential
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("connection_id")] public Guid ConnectionId { get; set; }
    [Column("protected_token")] public string ProtectedToken { get; set; } = null!;
    [Column("token_expires_at")] public DateTimeOffset? TokenExpiresAt { get; set; }
}

[Table("gmail_sync_runs", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(ConnectionId), nameof(Id))]
public sealed class GmailRun
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("connection_id")] public Guid ConnectionId { get; set; }
    [Column("id")] public Guid Id { get; set; }
    [Column("manual")] public bool Manual { get; set; }
    [Column("status")] public RunState Status { get; set; }
    [Column("queued_at")] public DateTimeOffset QueuedAt { get; set; }
    [Column("started_at")] public DateTimeOffset? StartedAt { get; set; }
    [Column("finished_at")] public DateTimeOffset? FinishedAt { get; set; }
    [Column("lease")] public Guid? Lease { get; set; }
    [Column("lease_until")] public DateTimeOffset? LeaseUntil { get; set; }
    [Column("scanned")] public int Scanned { get; set; }
    [Column("parsed")] public int Parsed { get; set; }
    [Column("ignored")] public int Ignored { get; set; }
    [Column("review")] public int Review { get; set; }
    [Column("failed")] public int Failed { get; set; }
    [Column("failure")] public string? Failure { get; set; }
}

[Table("gmail_messages", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(ConnectionId), nameof(MessageId))]
public sealed class GmailMessage
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("connection_id")] public Guid ConnectionId { get; set; }
    [Column("message_id")] public string MessageId { get; set; } = null!;
    [Column("status")] public MessageState Status { get; set; }
    [Column("result", TypeName = "jsonb")] public string? Result { get; set; }
    [Column("processed_at")] public DateTimeOffset ProcessedAt { get; set; }
    [Column("attempts")] public int Attempts { get; set; }
}
