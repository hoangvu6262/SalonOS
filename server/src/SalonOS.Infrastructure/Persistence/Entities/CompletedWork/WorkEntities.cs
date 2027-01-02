using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SalonOS.Infrastructure.Persistence.Entities.CompletedWork;

[Table("work_submissions", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(AppointmentId), nameof(Revision))]
public sealed record WorkSubmissionEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; init; }
    [Column("branch_id")] public Guid BranchId { get; init; }
    [Column("appointment_id")] public Guid AppointmentId { get; init; }
    [Column("revision")] public long Revision { get; init; }
    [Column("appointment_version")] public long AppointmentVersion { get; init; }
    [Column("actor_member_id")] public Guid ActorMemberId { get; init; }
    [Column("employee_id")] public Guid EmployeeId { get; init; }
    [Column("start_at")] public DateTimeOffset StartAt { get; init; }
    [Column("service_end_at")] public DateTimeOffset ServiceEndAt { get; init; }
    [Column("submitted_at")] public DateTimeOffset SubmittedAt { get; init; }
    [Column("request_id")] public Guid RequestId { get; init; }
    [Column("request_identity")] public string RequestIdentity { get; init; } = null!;
    [Column("currency")] public string Currency { get; init; } = null!;
    [Column("points")] public decimal Points { get; init; }
    [Column("discount")] public decimal Discount { get; init; }
    [Column("notes")] public string? Notes { get; init; }
    [Column("source_id")] public Guid SourceId { get; init; }
    [Column("source_name")] public string SourceName { get; init; } = null!;
    [Column("source_fixed_fee")] public decimal SourceFixedFee { get; init; }
    [Column("source_currency")] public string? SourceCurrency { get; init; }
    [Column("source_percentage")] public decimal SourcePercentage { get; init; }
}

[Table("work_payments", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(AppointmentId), nameof(Revision), nameof(SortOrder))]
public sealed record WorkPaymentEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; init; }
    [Column("branch_id")] public Guid BranchId { get; init; }
    [Column("appointment_id")] public Guid AppointmentId { get; init; }
    [Column("revision")] public long Revision { get; init; }
    [Column("sort_order")] public int SortOrder { get; init; }
    [Column("method_id")] public Guid MethodId { get; init; }
    [Column("method_name")] public string MethodName { get; init; } = null!;
    [Column("method_percentage")] public decimal MethodPercentage { get; init; }
    [Column("amount")] public decimal Amount { get; init; }
}
