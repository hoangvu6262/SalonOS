using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SalonOS.Infrastructure.Persistence.Entities.Appointments;

[Table("appointments", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(Id))]
public sealed class AppointmentEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("id")] public Guid Id { get; set; }
    [Column("booking_source_id")] public Guid? BookingSourceId { get; set; }
    [Column("customer_id")] public Guid CustomerId { get; set; }
    [Column("employee_id")] public Guid? EmployeeId { get; set; }
    [Column("status")] public string Status { get; set; } = string.Empty;
    [Column("start_at")] public DateTimeOffset StartAt { get; set; }
    [Column("service_end_at")] public DateTimeOffset ServiceEndAt { get; set; }
    [Column("cleanup_end_at")] public DateTimeOffset CleanupEndAt { get; set; }
    [Column("duration_minutes")] public int DurationMinutes { get; set; }
    [Column("cleanup_minutes")] public int CleanupMinutes { get; set; }
    [Column("notes")] public string? Notes { get; set; }
    [Column("request_id")] public Guid RequestId { get; set; }
    [Column("created_by_member_id")] public Guid CreatedByMemberId { get; set; }
    [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
    [Column("updated_at")] public DateTimeOffset UpdatedAt { get; set; }
    [Column("version")] public long Version { get; set; }
}

[Table("appointment_services", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(AppointmentId), nameof(ServiceId))]
public sealed class AppointmentServiceEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("appointment_id")] public Guid AppointmentId { get; set; }
    [Column("service_id")] public Guid ServiceId { get; set; }
    [Column("sort_order")] public int SortOrder { get; set; }
}

[Table("appointment_history", Schema = "public")]
[PrimaryKey(nameof(OrganizationId), nameof(BranchId), nameof(Id))]
public sealed class AppointmentHistoryEntity
{
    [Column("organization_id")] public Guid OrganizationId { get; set; }
    [Column("branch_id")] public Guid BranchId { get; set; }
    [Column("id")] public Guid Id { get; set; }
    [Column("appointment_id")] public Guid AppointmentId { get; set; }
    [Column("event_type")] public string EventType { get; set; } = string.Empty;
    [Column("actor_member_id")] public Guid ActorMemberId { get; set; }
    [Column("occurred_at")] public DateTimeOffset OccurredAt { get; set; }
    [Column("reason")] public string? Reason { get; set; }
    [Column("previous_status")] public string? PreviousStatus { get; set; }
    [Column("new_status")] public string NewStatus { get; set; } = string.Empty;
    [Column("previous_employee_id")] public Guid? PreviousEmployeeId { get; set; }
    [Column("new_employee_id")] public Guid? NewEmployeeId { get; set; }
    [Column("previous_start_at")] public DateTimeOffset? PreviousStartAt { get; set; }
    [Column("new_start_at")] public DateTimeOffset NewStartAt { get; set; }
}
